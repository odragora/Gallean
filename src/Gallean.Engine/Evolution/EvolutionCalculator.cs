using System.Collections.Immutable;

namespace Gallean.Engine;

/// <summary>
/// Evolution mode: capital buildings replace hireable units with their higher-tier versions and evolve
/// existing units of that line in place.
/// </summary>
public static class EvolutionCalculator
{
    /// <summary>
    /// Units the player can hire in cities and the capital. Without the mode this is the race's base unit list.
    /// With the mode, each base unit is replaced by the highest tier of its line that the player's buildings unlock.
    /// </summary>
    public static ImmutableArray<UnitDefinitionId> GetHireableUnits(
        WorldPlayer player,
        IGameDefinitionProvider definitions,
        GlobalVariables globals)
    {
        ImmutableArray<UnitDefinitionId> baseUnits = definitions.GetRace(player.Race).Units;

        if (globals.Evolution is null)
        {
            return baseUnits;
        }

        ImmutableArray<UnitDefinitionId>.Builder result = ImmutableArray.CreateBuilder<UnitDefinitionId>(baseUnits.Length);

        foreach (UnitDefinitionId unitId in baseUnits)
        {
            result.Add(GetEvolvedUnitId(unitId, player.Buildings, definitions));
        }

        return result.MoveToImmutable();
    }

    /// <summary>
    /// Follows the unit's upgrade line through every upgrade whose building the player has acquired.
    /// Upgrades that need no building are not followed: those still come from experience.
    /// </summary>
    internal static UnitDefinitionId GetEvolvedUnitId(
        UnitDefinitionId unitId,
        WorldPlayerBuildings buildings,
        IGameDefinitionProvider definitions)
    {
        UnitDefinitionId current = unitId;
        HashSet<UnitDefinitionId> visited = [current];

        while (TryGetBuildingUpgrade(current, buildings, definitions, out UnitDefinitionId next) && visited.Add(next))
        {
            current = next;
        }

        return current;
    }

    /// <summary>
    /// Returns the unit evolved to the tier the player's buildings allow, or <c>null</c> when nothing changes.
    /// The unit keeps the levels it earned above its tier's base level, its experience (capped below the next level)
    /// and its hitpoint ratio. Dead units change type and stay dead. Type-locked units are left alone.
    /// </summary>
    internal static WorldUnit? Evolve(WorldUnit unit, WorldPlayerBuildings buildings, IEngineContext context)
    {
        if (unit.IsTypeLocked)
        {
            return null;
        }

        UnitDefinitionId targetId = GetEvolvedUnitId(unit.DefinitionId, buildings, context.Definitions);

        if (targetId == unit.DefinitionId)
        {
            return null;
        }

        UnitDefinition from = context.Definitions.GetUnit(unit.DefinitionId);
        UnitDefinition to = context.Definitions.GetUnit(targetId);
        int earnedLevels = Math.Max(0, unit.Level - from.Level);

        WorldUnit evolved = unit with
        {
            DefinitionId = targetId,
            Level = to.Level + earnedLevels
        };

        UnitStats oldStats = context.UnitStats.GetWorldUnitStats(unit);
        UnitStats newStats = context.UnitStats.GetWorldUnitStats(evolved);

        return evolved with
        {
            Hitpoints = ScaleHitpoints(unit.Hitpoints, oldStats.MaxHitpoints, newStats.MaxHitpoints),
            Experience = Math.Clamp(unit.Experience, 0, Math.Max(0, newStats.ExperienceNextLevel - 1))
        };
    }

    internal static int ScaleHitpoints(int hitpoints, int oldMaxHitpoints, int newMaxHitpoints)
    {
        if (hitpoints <= 0 || oldMaxHitpoints <= 0)
        {
            return Math.Max(0, Math.Min(hitpoints, newMaxHitpoints));
        }

        long scaled = (((long)hitpoints * newMaxHitpoints) + (oldMaxHitpoints / 2)) / oldMaxHitpoints;

        return (int)Math.Clamp(scaled, 1, newMaxHitpoints);
    }

    private static bool TryGetBuildingUpgrade(
        UnitDefinitionId unitId,
        WorldPlayerBuildings buildings,
        IGameDefinitionProvider definitions,
        out UnitDefinitionId next)
    {
        foreach (UnitUpgradeDefinition upgrade in definitions.GetUnitUpgrades(unitId))
        {
            if (upgrade.RequiredBuildingId is { } buildingId && buildings.Acquired.Contains(buildingId))
            {
                next = upgrade.ToUnitId;
                return true;
            }
        }

        next = default;
        return false;
    }
}
