namespace Gallean.Engine.Tests;

public sealed class EvolutionAiTests
{
    private static readonly GlobalVariables EvolutionGlobals = new() { Evolution = EvolutionRules.Default };

    private static readonly WorldPlayerBuildingDefinitionId KnightHallId = new("KnightHall");
    private static readonly WorldPlayerBuildingDefinitionId ArcherHallId = new("ArcherHall");
    private static readonly WorldPlayerBuildingDefinitionId TempleId = new("Temple");

    private static readonly UnitDefinition Squire = TestHelpers.SimpleUnitDefinition("squire", maxHitpoints: 100, initiative: 50, damage: 10);
    private static readonly UnitDefinition Knight = TestHelpers.SimpleUnitDefinition("knight", maxHitpoints: 200, initiative: 50, damage: 20) with
    {
        Level = 2,
        PreviousUnitId = Squire.Id,
        RequiredBuildingId = KnightHallId
    };
    private static readonly UnitDefinition Archer = TestHelpers.SimpleUnitDefinition("archer", maxHitpoints: 50, initiative: 60, damage: 15);
    private static readonly UnitDefinition Marksman = TestHelpers.SimpleUnitDefinition("marksman", maxHitpoints: 80, initiative: 60, damage: 30) with
    {
        Level = 2,
        PreviousUnitId = Archer.Id,
        RequiredBuildingId = ArcherHallId
    };
    private static readonly UnitDefinition Leader = TestHelpers.SimpleLeaderDefinition(
        TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10),
        movementPoints: 6,
        leadership: 3);

    private static readonly WorldPlayerBuildingDefinition KnightHall = TestHelpers.SimpleBuildingDefinition(KnightHallId, WorldPlayerBuildingCategory.Unit) with
    {
        Cost = new WorldResourceSet(200, 0, 0, 0, 0, 0)
    };
    private static readonly WorldPlayerBuildingDefinition ArcherHall = TestHelpers.SimpleBuildingDefinition(ArcherHallId, WorldPlayerBuildingCategory.Unit) with
    {
        Cost = new WorldResourceSet(200, 0, 0, 0, 0, 0)
    };
    private static readonly WorldPlayerBuildingDefinition Temple = TestHelpers.SimpleBuildingDefinition(TempleId, WorldPlayerBuildingCategory.Heal) with
    {
        Cost = new WorldResourceSet(100, 0, 0, 0, 0, 0)
    };

    [Test]
    public void BuildOrderPrefersUnitBuildingForOwnArmyTest()
    {
        (WorldEngine engine, WorldPlayer player, IEngineContext context) = CreateEngine(EvolutionGlobals, gold: 1000);

        IReadOnlyList<WorldPlayerBuildingDefinitionId> order = EvolutionAiBuildOrder.GetOrder(player, engine.State, context);

        // Both halls improve one hireable unit; only the Knight Hall also upgrades the two squires the AI owns.
        Assert.That(order, Is.EqualTo(new[] { KnightHallId, ArcherHallId, TempleId }));
    }

    [Test]
    public void AiBuildsUnitBuildingFirstTest()
    {
        (WorldEngine evolution, WorldPlayer player, _) = CreateEngine(EvolutionGlobals, gold: 300);
        (WorldEngine vanilla, _, _) = CreateEngine(new GlobalVariables(), gold: 300);

        Assert.That(GetConstructedBuildings(evolution), Is.EqualTo(new[] { KnightHallId }));
        Assert.That(GetConstructedBuildings(vanilla), Is.EqualTo(new[] { TempleId }));
        Assert.That(player.IsAi, Is.True);
    }

    [Test]
    public void AiSavesGoldForUnitBuildingTest()
    {
        (WorldEngine evolution, _, _) = CreateEngine(EvolutionGlobals, gold: 150);
        (WorldEngine vanilla, _, _) = CreateEngine(new GlobalVariables(), gold: 150);

        Assert.That(GetConstructedBuildings(evolution), Is.Empty);
        Assert.That(GetConstructedBuildings(vanilla), Is.EqualTo(new[] { TempleId }));
    }

    [TestCase(WorldDifficulty.Easy, 0)]
    [TestCase(WorldDifficulty.Average, 25)]
    [TestCase(WorldDifficulty.Hard, 50)]
    [TestCase(WorldDifficulty.VeryHard, 75)]
    public void AiBonusGoldTest(WorldDifficulty difficulty, int percent)
    {
        WorldResourceSet income = new(200, 10, 0, 0, 0, 0);

        Assert.That(
            EvolutionIncomeCalculator.AddAiBonusGold(income, difficulty, EvolutionGlobals),
            Is.EqualTo(income with { Gold = 200 + (200 * percent / 100) }));
        Assert.That(EvolutionIncomeCalculator.AddAiBonusGold(income, difficulty, new GlobalVariables()), Is.EqualTo(income));
    }

    [Test]
    public void AiIncomeIncludesBonusGoldTest()
    {
        (WorldEngine evolution, WorldPlayer player, _) = CreateEngine(EvolutionGlobals, gold: 0, WorldDifficulty.Hard);
        (WorldEngine vanilla, _, _) = CreateEngine(new GlobalVariables(), gold: 0, WorldDifficulty.Hard);

        int evolutionGold = evolution.DispatchCommand(new WorldGetPlayerInfoCommand(player.Id)).Data!.TotalIncome.Gold;
        int vanillaGold = vanilla.DispatchCommand(new WorldGetPlayerInfoCommand(player.Id)).Data!.TotalIncome.Gold;

        Assert.That(vanillaGold, Is.GreaterThan(0));
        Assert.That(evolutionGold, Is.EqualTo(vanillaGold + (vanillaGold * 50 / 100)));
    }

    [Test]
    public void AiGetsNoAutoExperienceTest()
    {
        WorldMap map = TestHelpers.SimpleMap(8, 1);

        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map) with
        {
            FogOfWar = TestHelpers.BuildFogOfWar(["......??"])
        };
        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map) with { IsAi = true };

        WorldStack aiStack = TestHelpers.SimpleStack(
            new WorldStackId("Ai"),
            ai.Id,
            new WorldPosition(7, 0),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), Leader), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("soldier"), Squire), GridPosition.FrontTop, false)
                .Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(EvolutionGlobals)
            .WithDefinition(Leader)
            .WithDefinition(Squire)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithStack(aiStack)
            .Build();

        WorldCommandResult result = engine.DispatchCommand(new WorldEndTurnCommand());

        Assert.That(result.Failed, Is.False);
        Assert.That(result.Events.OfType<WorldUnitExperienceGainedEvent>(), Is.Empty);
        Assert.That(result.Events.OfType<WorldTurnResourcesGeneratedEvent>(), Is.Not.Empty);
    }

    private static List<WorldPlayerBuildingDefinitionId> GetConstructedBuildings(WorldEngine engine)
    {
        WorldCommandResult result = engine.DispatchCommand(new WorldAiActionCommand());

        Assert.That(result.Failed, Is.False);

        return [.. result.Events.OfType<WorldBuildingConstructedEvent>().Select(ev => ev.BuildingId)];
    }

    private static (WorldEngine Engine, WorldPlayer Player, IEngineContext Context) CreateEngine(
        GlobalVariables globals,
        int gold,
        WorldDifficulty difficulty = WorldDifficulty.Average)
    {
        WorldMap map = TestHelpers.BuildMap([
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^^^",
            "^^^^..",
            "^^^^.."
        ]);

        WorldPlayer ai = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Human, map) with
        {
            IsAi = true,
            Resources = new WorldResourceSet(gold, 0, 0, 0, 0, 0),
            Buildings = new WorldPlayerBuildings([KnightHallId, ArcherHallId, TempleId], [])
        };
        WorldPlayer human = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldStack stack = TestHelpers.SimpleStack(
            new WorldStackId("Stack1"),
            ai.Id,
            new WorldPosition(4, 4),
            new UnitGrid<WorldUnit>.Builder()
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("leader"), Leader), GridPosition.BackBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("squire1"), Squire), GridPosition.FrontBottom, false)
                .Place(TestHelpers.SimpleUnit(new WorldUnitId("squire2"), Squire), GridPosition.FrontCenter, false)
                .Build(),
            movementPoints: 6);

        WorldRaceDefinition race = TestHelpers.SimpleRace(WorldRace.Human, new GlobalTextId("Human"), WorldMapTerrain.Human) with
        {
            Income = new WorldResourceSet(100, 0, 0, 0, 0, 0),
            Units = [Squire.Id, Archer.Id]
        };

        (WorldEngine engine, IEngineContext context) = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDifficulty(difficulty)
            .WithDefinition(Leader)
            .WithDefinition(Squire)
            .WithDefinition(Knight)
            .WithDefinition(Archer)
            .WithDefinition(Marksman)
            .WithUnitUpgrade(new UnitUpgradeDefinition(Squire.Id, Knight.Id, KnightHallId))
            .WithUnitUpgrade(new UnitUpgradeDefinition(Archer.Id, Marksman.Id, ArcherHallId))
            .WithDefinition(KnightHall)
            .WithDefinition(ArcherHall)
            .WithDefinition(Temple)
            .WithRace(race)
            .WithDefinition(TestHelpers.SimpleLord(ai.LordId, ai.Race, LordCategory.Warrior))
            .WithPlayer(ai)
            .WithDefinition(TestHelpers.SimpleLord(human.LordId, human.Race, LordCategory.Warrior))
            .WithPlayer(human)
            .WithCapital(TestHelpers.SimpleCapital(new WorldFortificationId("cap"), ai.Id, new WorldPosition(4, 4), UnitGrid<WorldUnit>.Empty))
            .WithStack(stack)
            .BuildEngineWithContext();

        return (engine, ai, context);
    }
}
