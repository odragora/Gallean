namespace Gallean.Engine;

internal partial class WorldEngine
{
    /// <summary>
    /// Evolution mode: when a player constructs a building, and at the start of each of their turns (to catch units
    /// that joined later, such as mercenaries), every unit of theirs whose line the buildings unlock is evolved.
    /// </summary>
    private sealed class EvolutionUnitUpgradeRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldBuildingConstructedEvent ev, WorldState state)
        {
            return EvolveUnits(ev.PlayerId, state);
        }

        public override EventRuleResult<WorldEvent> Visit(WorldTurnStartedEvent ev, WorldState state)
        {
            return EvolveUnits(ev.PlayerId, state);
        }

        private EventRuleResult<WorldEvent> EvolveUnits(WorldPlayerId playerId, WorldState state)
        {
            if (Context.Globals.Evolution is null)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            WorldPlayer player = state.Players[playerId];
            List<WorldEvent> events = [];

            foreach (WorldStack stack in state.Stacks.Values)
            {
                if (stack.OwnerId == playerId)
                {
                    AddEvents(events, new WorldUnitGroup.Stack(stack.Id), stack.Units, player.Buildings);
                }
            }

            foreach (WorldFortification fortification in state.Fortifications.Values)
            {
                if (fortification.Owner == playerId)
                {
                    AddEvents(events, new WorldUnitGroup.Fortification(fortification.Id), fortification.Garrison, player.Buildings);
                }
            }

            if (events.Count == 0)
            {
                return EventRuleResult<WorldEvent>.Empty;
            }

            return EventRuleResult<WorldEvent>.Append([.. events]);
        }

        private void AddEvents(List<WorldEvent> events, WorldUnitGroup group, UnitGrid<WorldUnit> units, WorldPlayerBuildings buildings)
        {
            foreach ((WorldUnit unit, GridPosition _) in units.GetUnits())
            {
                if (EvolutionCalculator.Evolve(unit, buildings, Context) is { } evolved)
                {
                    events.Add(new WorldUnitUpgradedEvent(group, unit.Id, evolved.DefinitionId, evolved.Level, evolved.Hitpoints));

                    if (evolved.Experience > 0)
                    {
                        events.Add(new WorldUnitExperienceGainedEvent(group, unit.Id, evolved.Experience));
                    }
                }
            }
        }
    }
}
