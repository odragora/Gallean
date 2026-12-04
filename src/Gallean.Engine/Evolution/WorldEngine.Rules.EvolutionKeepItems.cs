namespace Gallean.Engine;

internal partial class WorldEngine
{
    /// <summary>
    /// Evolution mode: drops the "item used" event for orbs and talismans after a battle,
    /// so they keep their charges and stay equipped.
    /// </summary>
    private sealed class EvolutionKeepItemsRule(IEngineContext context) : WorldEventRule(context)
    {
        public override EventRuleResult<WorldEvent> Visit(WorldItemUsedEvent ev, WorldState state)
        {
            ItemDefinition definition = Context.Definitions.GetItem(ev.Item.DefinitionId);

            if (EvolutionItemCalculator.IsKeptAfterUse(definition, Context.Globals))
            {
                return EventRuleResult<WorldEvent>.Consume();
            }

            return EventRuleResult<WorldEvent>.Empty;
        }
    }
}
