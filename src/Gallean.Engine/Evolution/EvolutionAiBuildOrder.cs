namespace Gallean.Engine;

/// <summary>
/// Evolution mode: the order in which the AI wants its buildings. Unit buildings come first, because under the mode
/// they are the main source of army power; among them the AI prefers the branch that upgrades most of the units it
/// already has, then the one that improves most of its hire list. Heal, guild and spell buildings follow.
/// </summary>
internal static class EvolutionAiBuildOrder
{
    private const int UnitBuildingBaseScore = 1000;
    private const int OwnedUnitScore = 100;
    private const int HireableUnitScore = 50;

    /// <summary>
    /// Buildings the player could construct now if gold allowed (prerequisites met, branch not locked), best first.
    /// </summary>
    public static IReadOnlyList<WorldPlayerBuildingDefinitionId> GetOrder(WorldPlayer player, WorldState state, IEngineContext context)
    {
        Dictionary<WorldPlayerBuildingDefinitionId, int> ownedUpgrades = CountUpgrades(EnumerateOwnedUnits(player.Id, state), context.Definitions);
        Dictionary<WorldPlayerBuildingDefinitionId, int> hireUpgrades = CountUpgrades(
            EvolutionCalculator.GetHireableUnits(player, context.Definitions, context.Globals),
            context.Definitions);

        List<(WorldPlayerBuildingDefinitionId Id, int Score, int Cost)> candidates = [];

        foreach (WorldPlayerBuildingDefinitionId buildingId in player.Buildings.Available)
        {
            PlayerBuildingsCalculator.BuildingInfo info = PlayerBuildingsCalculator.GetInfo(player.Buildings, buildingId, context.Definitions);

            if (info.Status != WorldPlayerBuildingStatus.Constructible)
            {
                continue;
            }

            WorldPlayerBuildingDefinition building = context.Definitions.GetPlayerBuilding(buildingId);
            int score = GetScore(building, ownedUpgrades.GetValueOrDefault(buildingId), hireUpgrades.GetValueOrDefault(buildingId));

            candidates.Add((buildingId, score, building.Cost.Gold));
        }

        return [.. candidates
            .OrderByDescending(candidate => candidate.Score)
            .ThenBy(candidate => candidate.Cost)
            .ThenBy(candidate => candidate.Id)
            .Select(candidate => candidate.Id)];
    }

    internal static int GetScore(WorldPlayerBuildingDefinition building, int ownedUnitsUpgraded, int hireableUnitsUpgraded)
    {
        return building.Category switch
        {
            WorldPlayerBuildingCategory.Unit => UnitBuildingBaseScore + (ownedUnitsUpgraded * OwnedUnitScore) + (hireableUnitsUpgraded * HireableUnitScore),
            WorldPlayerBuildingCategory.Heal => 500,
            WorldPlayerBuildingCategory.Guild => 300,
            WorldPlayerBuildingCategory.Spell => 200
        };
    }

    private static Dictionary<WorldPlayerBuildingDefinitionId, int> CountUpgrades(
        IEnumerable<UnitDefinitionId> unitIds,
        IGameDefinitionProvider definitions)
    {
        Dictionary<WorldPlayerBuildingDefinitionId, int> result = [];

        foreach (UnitDefinitionId unitId in unitIds)
        {
            foreach (UnitUpgradeDefinition upgrade in definitions.GetUnitUpgrades(unitId))
            {
                if (upgrade.RequiredBuildingId is { } buildingId)
                {
                    result[buildingId] = result.GetValueOrDefault(buildingId) + 1;
                }
            }
        }

        return result;
    }

    private static IEnumerable<UnitDefinitionId> EnumerateOwnedUnits(WorldPlayerId playerId, WorldState state)
    {
        foreach (WorldStack stack in state.Stacks.Values)
        {
            if (stack.OwnerId == playerId)
            {
                foreach ((WorldUnit unit, GridPosition _) in stack.Units.GetUnits())
                {
                    if (unit.IsAlive && !unit.IsTypeLocked)
                    {
                        yield return unit.DefinitionId;
                    }
                }
            }
        }

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            if (fortification.Owner == playerId)
            {
                foreach ((WorldUnit unit, GridPosition _) in fortification.Garrison.GetUnits())
                {
                    if (unit.IsAlive && !unit.IsTypeLocked)
                    {
                        yield return unit.DefinitionId;
                    }
                }
            }
        }
    }
}
