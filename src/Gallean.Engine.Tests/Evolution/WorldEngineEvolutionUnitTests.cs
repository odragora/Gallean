namespace Gallean.Engine.Tests;

public sealed class WorldEngineEvolutionUnitTests
{
    private static readonly GlobalVariables EvolutionGlobals = new() { Evolution = EvolutionRules.Default };

    private static readonly WorldPlayerBuildingDefinitionId BarracksId = new("Barracks");

    private static readonly UnitDefinition Squire = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 50, damage: 10);

    private static readonly UnitDefinition Knight = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 200, initiative: 50, damage: 20) with
    {
        Level = 2,
        PreviousUnitId = Squire.Id,
        RequiredBuildingId = BarracksId,
        PurchaseCost = new WorldResourceSet(150, 0, 0, 0, 0, 0),
        ExperienceNextLevel = 2000
    };

    private static readonly UnitDefinition Leader = TestHelpers.SimpleLeaderDefinition(
        TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
        movementPoints: 20,
        leadership: 6);

    private static readonly WorldPlayerBuildingDefinition Barracks = TestHelpers.SimpleBuildingDefinition(BarracksId, WorldPlayerBuildingCategory.Unit) with
    {
        Cost = new WorldResourceSet(100, 0, 0, 0, 0, 0)
    };

    [Test]
    public void ConstructBuildingEvolvesUnitsTest()
    {
        WorldMap map = BuildMap();
        WorldPlayer player = CreatePlayer(map, acquired: []);

        WorldUnit veteran = TestHelpers.SimpleUnit(new WorldUnitId("veteran"), Squire) with { Level = 3, Hitpoints = 60, Experience = 300 };
        WorldUnit fresh = TestHelpers.SimpleUnit(new WorldUnitId("fresh"), Squire);
        WorldUnit locked = TestHelpers.SimpleUnit(new WorldUnitId("locked"), Squire) with { IsTypeLocked = true };
        WorldUnit dead = TestHelpers.SimpleUnit(new WorldUnitId("dead"), Squire) with { Hitpoints = 0 };

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("stack"),
            player.Id,
            new WorldPosition(0, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), Leader), GridPosition.FrontBottom, false)
                .Place(veteran, GridPosition.FrontTop, false)
                .Place(locked, GridPosition.BackTop, false)
                .Place(dead, GridPosition.BackBottom, false)
                .Build(),
            movementPoints: 20);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.SingleUnitGrid(fresh.Id, Squire));

        WorldEngine engine = CreateEngineBuilder(map, player, EvolutionGlobals)
            .WithStack(stack)
            .WithCapital(capital)
            .Build();

        WorldUnitGroup stackGroup = new WorldUnitGroup.Stack(stack.Id);
        WorldUnitGroup capitalGroup = new WorldUnitGroup.Fortification(capital.Id);

        const int expectedHitpoints = 110;

        // Veteran: 2 earned levels on top of the Knight's level 2, max HP 120 -> 220, HP ratio and XP kept.
        engine.CheckCommand(new WorldConstructBuildingCommand(player.Id, BarracksId), [
            new WorldBuildingConstructedEvent(player.Id, BarracksId),
            new WorldUnitUpgradedEvent(stackGroup, veteran.Id, Knight.Id, Level: 4, Hitpoints: expectedHitpoints),
            new WorldUnitExperienceGainedEvent(stackGroup, veteran.Id, 300),
            new WorldUnitUpgradedEvent(stackGroup, dead.Id, Knight.Id, Level: 2, Hitpoints: 0),
            new WorldUnitUpgradedEvent(capitalGroup, fresh.Id, Knight.Id, Level: 2, Hitpoints: 200)
        ]);

        WorldUnit evolvedVeteran = engine.State.Stacks[stack.Id].Units.GetUnit(veteran.Id);

        Assert.That(evolvedVeteran, Is.EqualTo(veteran with { DefinitionId = Knight.Id, Level = 4, Hitpoints = expectedHitpoints, Experience = 300 }));
        Assert.That(engine.State.Stacks[stack.Id].Units.GetUnit(locked.Id), Is.EqualTo(locked));
    }

    [Test]
    public void ModeOffDoesNotEvolveUnitsTest()
    {
        WorldMap map = BuildMap();
        WorldPlayer player = CreatePlayer(map, acquired: []);
        WorldUnit fresh = TestHelpers.SimpleUnit(new WorldUnitId("fresh"), Squire);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.SingleUnitGrid(fresh.Id, Squire));

        WorldEngine engine = CreateEngineBuilder(map, player, new GlobalVariables())
            .WithCapital(capital)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommand(new WorldConstructBuildingCommand(player.Id, BarracksId), [
            new WorldBuildingConstructedEvent(player.Id, BarracksId)
        ]);
    }

    [Test]
    public void TurnStartEvolvesLateUnitsTest()
    {
        WorldMap map = BuildMap();
        WorldPlayer player = CreatePlayer(map, acquired: [BarracksId]);
        WorldUnit fresh = TestHelpers.SimpleUnit(new WorldUnitId("fresh"), Squire);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            TestHelpers.SingleUnitGrid(fresh.Id, Squire));

        WorldEngine engine = CreateEngineBuilder(map, player, EvolutionGlobals)
            .WithCapital(capital)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        Assert.That(
            engine.State.Fortifications[capital.Id].Garrison.GetUnit(fresh.Id),
            Is.EqualTo(fresh with { DefinitionId = Knight.Id, Level = 2, Hitpoints = 200 }));
    }

    [Test]
    public void HireListUsesEvolvedUnitsTest()
    {
        WorldMap map = BuildMap();
        WorldPlayer player = CreatePlayer(map, acquired: [BarracksId]);

        WorldCapital capital = TestHelpers.SimpleCapital(
            new WorldFortificationId("cap"),
            player.Id,
            new WorldPosition(4, 4),
            UnitGrid<WorldUnit>.Empty);

        WorldEngine engine = CreateEngineBuilder(map, player, EvolutionGlobals)
            .WithCapital(capital)
            .Build();

        _ = engine.DispatchCommand(new WorldStartGameCommand());

        engine.CheckCommandError(
            new WorldPurchaseUnitCommand(capital.Id, Squire.Id, GridPosition.FrontBottom),
            WorldCommandError.UnitNotAvailable);

        engine.CheckCommand(
            new WorldPurchaseUnitCommand(capital.Id, Knight.Id, GridPosition.FrontBottom),
            [
                new WorldUnitPurchasedEvent(capital.Id, TestHelpers.SimpleUnit(new WorldUnitId("Unit0001"), Knight), GridPosition.FrontBottom, Knight.PurchaseCost)
            ]);
    }

    [Test]
    public void HireListWithoutBuildingTest()
    {
        WorldMap map = BuildMap();
        WorldPlayer player = CreatePlayer(map, acquired: []);
        IGameDefinitionProvider definitions = CreateDefinitions();

        Assert.That(
            EvolutionCalculator.GetHireableUnits(player, definitions, EvolutionGlobals),
            Is.EqualTo(new[] { Squire.Id }));
        Assert.That(
            EvolutionCalculator.GetHireableUnits(player with { Buildings = new WorldPlayerBuildings([BarracksId], [BarracksId]) }, definitions, new GlobalVariables()),
            Is.EqualTo(new[] { Squire.Id }));
        Assert.That(
            EvolutionCalculator.GetHireableUnits(player with { Buildings = new WorldPlayerBuildings([BarracksId], [BarracksId]) }, definitions, EvolutionGlobals),
            Is.EqualTo(new[] { Knight.Id }));
    }

    [Test]
    public void BlockedUpgradeBecomesDynamicTest()
    {
        IGameDefinitionProvider definitions = CreateDefinitions();
        WorldPlayerBuildings buildings = new([BarracksId], []);

        Assert.That(
            UnitUpgradeCalculator.GetUpgrade(Squire.Id, isTypeLocked: false, buildings, definitions),
            Is.EqualTo(new UnitUpgrade.Blocked(Knight.Id)));
        Assert.That(
            UnitUpgradeCalculator.GetUpgrade(Squire.Id, isTypeLocked: false, buildings, definitions, EvolutionRules.Default),
            Is.EqualTo(new UnitUpgrade.DynamicUpgrade()));
    }

    [TestCase(60, 120, 220, 110)]
    [TestCase(1, 100, 200, 2)]
    [TestCase(1, 300, 100, 1)]
    [TestCase(0, 100, 200, 0)]
    [TestCase(100, 100, 200, 200)]
    public void ScaleHitpointsTest(int hitpoints, int oldMax, int newMax, int expected)
    {
        Assert.That(EvolutionCalculator.ScaleHitpoints(hitpoints, oldMax, newMax), Is.EqualTo(expected));
    }

    private static WorldMap BuildMap()
    {
        return TestHelpers.BuildMap([
            ".......",
            ".......",
            ".......",
            ".......",
            "......."
        ]);
    }

    private static WorldPlayer CreatePlayer(WorldMap map, WorldPlayerBuildingDefinitionId[] acquired)
    {
        return TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            Resources = new WorldResourceSet(1000, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([BarracksId], [.. acquired])
        };
    }

    private static WorldRaceDefinition CreateRace()
    {
        return TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Human"), WorldMapTerrain.Human) with
        {
            Units = [Squire.Id]
        };
    }

    private static UnitDynamicUpgradeDefinition DynamicUpgrade(UnitDefinition definition)
    {
        UnitDynamicUpgrade perLevel = UnitDynamicUpgrade.Empty with { MaxHitpoints = 10 };

        return new UnitDynamicUpgradeDefinition(definition.Id, UpgradeChangeLevel: 10, perLevel, perLevel);
    }

    private static IGameDefinitionProvider CreateDefinitions()
    {
        return new TestGameDefinitionProviderBuilder()
            .AddUnit(Squire)
            .AddUnit(Knight)
            .AddUnitUpgrade(new UnitUpgradeDefinition(Squire.Id, Knight.Id, BarracksId))
            .AddTechBuilding(Barracks)
            .AddRace(CreateRace())
            .Build();
    }

    private static TestWorldEngineBuilder CreateEngineBuilder(WorldMap map, WorldPlayer player, GlobalVariables globals)
    {
        return new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(Squire)
            .WithDefinition(Knight)
            .WithDefinition(Leader)
            .WithUnitUpgrade(new UnitUpgradeDefinition(Squire.Id, Knight.Id, BarracksId))
            .WithUnitDynamicUpgrade(DynamicUpgrade(Squire))
            .WithUnitDynamicUpgrade(DynamicUpgrade(Knight))
            .WithUnitDynamicUpgrade(DynamicUpgrade(Leader))
            .WithDefinition(Barracks)
            .WithRace(CreateRace())
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player);
    }
}
