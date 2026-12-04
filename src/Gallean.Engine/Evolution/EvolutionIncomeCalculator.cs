namespace Gallean.Engine;

/// <summary>
/// Evolution mode: every city the player owns pays gold each turn according to its level.
/// </summary>
internal static class EvolutionIncomeCalculator
{
    public static WorldResourceSet GetCitiesIncome(WorldPlayerId playerId, WorldState state, IEngineContext context)
    {
        if (context.Globals.Evolution is not { } evolution)
        {
            return WorldResourceSet.Empty;
        }

        int gold = 0;

        foreach (WorldFortification fortification in state.Fortifications.Values)
        {
            if (fortification is WorldCity city && city.OwnerId == playerId && !FortificationCalculator.IsRioting(city))
            {
                gold += evolution.GetCityGoldIncome(context.Definitions.GetCity(city.DefinitionId).Level);
            }
        }

        return new WorldResourceSet(gold, 0, 0, 0, 0, 0);
    }
}
