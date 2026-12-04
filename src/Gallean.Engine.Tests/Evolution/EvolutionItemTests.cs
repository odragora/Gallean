namespace Gallean.Engine.Tests;

public sealed class EvolutionItemTests
{
    private static readonly GlobalVariables EvolutionGlobals = new() { Evolution = EvolutionRules.Default };

    [TestCase(ItemCategory.Talisman, LeaderAbility.TalismanUse, true, false)]
    [TestCase(ItemCategory.Talisman, LeaderAbility.TalismanUse, false, true)]
    [TestCase(ItemCategory.Orb, LeaderAbility.OrbUse, true, true)]
    [TestCase(ItemCategory.Orb, LeaderAbility.OrbUse, false, true)]
    public void BattleItemUsedFlagTest(ItemCategory category, LeaderAbility ability, bool evolution, bool expectedUsed)
    {
        UnitDefinition leaderDefinition = TestHelpers.SimpleUnitDefinition("leader", maxHitpoints: 100, initiative: 50, damage: 10) with
        {
            Category = UnitCategory.Leader,
            LeaderCategory = UnitLeaderCategory.Fighter,
            LeaderAbilities = ability,
            Leadership = 1
        };
        UnitDefinition defenderDefinition = TestHelpers.SimpleUnitDefinition("defender", maxHitpoints: 10, initiative: 40, damage: 5);
        ItemDefinition item = SimpleItem("item", category, new HealItemEffect(10));

        BattleUnit leader = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), null, leaderDefinition.Id, BattleSide.Attacker, hitpoints: 40);
        BattleUnit defender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), null, defenderDefinition.Id, BattleSide.Defender, hitpoints: 10);

        BattleEngine engine = new TestBattleEngineBuilder()
            .WithGlobals(evolution ? EvolutionGlobals : new GlobalVariables())
            .WithDefinition(leaderDefinition)
            .WithDefinition(defenderDefinition)
            .WithDefinition(item)
            .WithAttacker(leader, GridPosition.FrontBottom)
            .WithDefender(defender, GridPosition.FrontBottom)
            .WithItem(new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, item.Id, Charges: 5, Used: false))
            .Build();

        BattleCommandResult result = engine.DispatchCommand(new BattleUseItemCommand(leader.Id, LeaderEquipmentSlot.Battle1, new BattleAttackUnitTarget(leader.Id)));

        Assert.That(result.Failed, Is.False);
        Assert.That(engine.State.Items.Single().Used, Is.EqualTo(expectedUsed));
    }

    [TestCase(ItemCategory.Orb, null)]
    [TestCase(ItemCategory.Talisman, 5)]
    public void ItemKeptAfterBattleTest(ItemCategory category, int? charges)
    {
        WorldMap map = TestHelpers.SimpleMap(3, 3);

        WorldPlayer player1 = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer player2 = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        UnitDefinition dummyDefinition = TestHelpers.SimpleLeaderDefinition(
            TestHelpers.SimpleUnitDefinition("dummy", maxHitpoints: 10, initiative: 50, damage: 5),
            movementPoints: 6, leadership: 6);

        ItemDefinition item = SimpleItem("item", category, new AttackItemEffect(new UnitAttackDefinitionId("fire")));
        WorldItem worldItem = new(new WorldItemId("Item"), item.Id, Charges: charges);
        LeaderEquipment equipment = LeaderEquipment.Empty.With(LeaderEquipmentSlot.Battle1, worldItem);

        WorldStack stack1 = TestHelpers.SimpleStack(
                new WorldStackId("Stack1"),
                player1.Id,
                new WorldPosition(0, 0),
                new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("dummy"), dummyDefinition), GridPosition.FrontBottom, false).Build(),
                movementPoints: 6) with
            {
                Equipment = equipment
            };

        WorldStack stack2 = TestHelpers.SimpleStack(
            new WorldStackId("Stack2"),
            player2.Id,
            new WorldPosition(2, 0),
            new UnitGrid<WorldUnit>.Builder().Place(TestHelpers.SimpleUnit(new WorldUnitId("dummy2"), dummyDefinition), GridPosition.FrontBottom, false).Build(),
            movementPoints: 6);

        WorldEngine engine = new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(EvolutionGlobals)
            .WithDefinition(dummyDefinition)
            .WithDefinition(item)
            .WithDefinition(TestHelpers.SimpleLord(player1.LordId, player1.Race, LordCategory.Warrior))
            .WithPlayer(player1)
            .WithDefinition(TestHelpers.SimpleLord(player2.LordId, player2.Race, LordCategory.Warrior))
            .WithPlayer(player2)
            .WithStack(stack1)
            .WithStack(stack2)
            .Build();

        BattleUnit survivingUnit = TestHelpers.SimpleBattleUnit(new BattleUnitId(0), new WorldUnitId("dummy"), dummyDefinition.Id, BattleSide.Attacker, hitpoints: 10);
        BattleUnit deadDefender = TestHelpers.SimpleBattleUnit(new BattleUnitId(1), new WorldUnitId("dummy"), dummyDefinition.Id, BattleSide.Defender, hitpoints: 0);

        BattleState finalBattleState = new(
            AttackerGrid: new UnitGrid<BattleUnit>.Builder().Place(survivingUnit, new GridPosition(0, 0), false).Build(),
            DefenderGrid: new UnitGrid<BattleUnit>.Builder().Place(deadDefender, GridPosition.FrontBottom, false).Build(),
            CurrentUnitTurn: new BattleUnitTurn(new BattleUnitId(0), BattleUnitTurnType.Normal),
            TurnQueue: [],
            WaitingQueue: [],
            Items: [new BattleItem(BattleSide.Attacker, LeaderEquipmentSlot.Battle1, item.Id, Charges: charges, Used: true)],
            CurrentRound: BattleRound.Normal(1),
            Outcome: new BattleOutcome(BattleSide.Attacker),
            Modifiers: BattleModifiers.None,
            Info: TestHelpers.SimpleBattleInfo());

        WorldCommandResult result = engine.DispatchCommand(new WorldResolveStackBattleCommand(stack1.Id, stack2.Id, finalBattleState, IsDuel: false));

        Assert.That(result.Failed, Is.False);
        Assert.That(result.Events.OfType<WorldItemUsedEvent>(), Is.Empty);
        Assert.That(engine.State.Stacks[stack1.Id].Equipment, Is.EqualTo(equipment));
    }

    private static ItemDefinition SimpleItem(string id, ItemCategory category, ItemEffect effect)
    {
        return new ItemDefinition(
            new ItemDefinitionId(id),
            new GlobalTextId("name"),
            new GlobalTextId("desc"),
            category,
            WorldResourceSet.Empty,
            EquipmentModifierId: null,
            EquipmentAttackId: null,
            Effect: effect,
            AnimationUnitId: null);
    }
}
