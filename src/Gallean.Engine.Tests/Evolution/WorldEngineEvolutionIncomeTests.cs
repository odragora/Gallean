namespace Gallean.Engine.Tests;

public sealed class WorldEngineEvolutionIncomeTests
{
    [Test]
    public void CitiesPayGoldByLevelTest()
    {
        WorldEngine evolution = CreateEngine(new GlobalVariables { Evolution = EvolutionRules.Default });
        WorldEngine vanilla = CreateEngine(new GlobalVariables());

        WorldGetPlayerInfoCommand.Result evolutionInfo = GetInfo(evolution);
        WorldGetPlayerInfoCommand.Result vanillaInfo = GetInfo(vanilla);

        // Level 1 (20) + level 3 (60). The other player's city and the rioting city pay nothing.
        WorldResourceSet citiesIncome = new(80, 0, 0, 0, 0, 0);

        Assert.That(evolutionInfo.TotalIncome, Is.EqualTo(ResourceSetCalculator.Add(vanillaInfo.TotalIncome, citiesIncome)));
        Assert.That(evolutionInfo.ResourceNodesIncome, Is.EqualTo(ResourceSetCalculator.Add(vanillaInfo.ResourceNodesIncome, citiesIncome)));
        Assert.That(evolutionInfo.CapitalIncome, Is.EqualTo(vanillaInfo.CapitalIncome));
    }

    [TestCase(1, 20)]
    [TestCase(3, 60)]
    [TestCase(5, 100)]
    [TestCase(9, 100)]
    [TestCase(0, 0)]
    public void CityGoldIncomeByLevelTest(int level, int expected)
    {
        Assert.That(EvolutionRules.Default.GetCityGoldIncome(level), Is.EqualTo(expected));
    }

    private static WorldGetPlayerInfoCommand.Result GetInfo(WorldEngine engine)
    {
        return engine.DispatchCommand(new WorldGetPlayerInfoCommand(new WorldPlayerId(1))).Data!;
    }

    private static WorldEngine CreateEngine(GlobalVariables globals)
    {
        WorldMap map = TestHelpers.SimpleMap(20, 20);

        WorldPlayer player = TestHelpers.SimplePlayer(new WorldPlayerId(1), WorldRace.Undead, map);
        WorldPlayer other = TestHelpers.SimplePlayer(new WorldPlayerId(2), WorldRace.Heretic, map);

        WorldCityDefinition level1 = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 1), WorldResourceSet.Empty);
        WorldCityDefinition level2 = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 2), WorldResourceSet.Empty);
        WorldCityDefinition level3 = TestHelpers.SimpleCityDefinition(new WorldCityDefinitionId(WorldRace.Neutral, 3), WorldResourceSet.Empty);

        return new TestWorldEngineBuilder()
            .WithMap(map)
            .WithGlobals(globals)
            .WithDefinition(level1)
            .WithDefinition(level2)
            .WithDefinition(level3)
            .WithDefinition(TestHelpers.SimpleLord(player.LordId, player.Race, LordCategory.Warrior))
            .WithPlayer(player)
            .WithDefinition(TestHelpers.SimpleLord(other.LordId, other.Race, LordCategory.Warrior))
            .WithPlayer(other)
            .WithCity(TestHelpers.SimpleCity(new WorldFortificationId("c1"), level1, player.Id, new WorldPosition(5, 5), UnitGrid<WorldUnit>.Empty))
            .WithCity(TestHelpers.SimpleCity(new WorldFortificationId("c3"), level3, player.Id, new WorldPosition(11, 5), UnitGrid<WorldUnit>.Empty))
            .WithCity(TestHelpers.SimpleCity(new WorldFortificationId("riot"), level2, player.Id, new WorldPosition(17, 5), UnitGrid<WorldUnit>.Empty) with { RiotTurns = 2 })
            .WithCity(TestHelpers.SimpleCity(new WorldFortificationId("other"), level2, other.Id, new WorldPosition(5, 15), UnitGrid<WorldUnit>.Empty))
            .Build();
    }
}
