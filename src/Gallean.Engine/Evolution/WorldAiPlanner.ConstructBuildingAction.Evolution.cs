namespace Gallean.Engine;

internal sealed partial class WorldAiPlanner
{
    private sealed partial record ConstructBuildingAction
    {
        /// <summary>
        /// Evolution mode: walks <see cref="EvolutionAiBuildOrder"/> and builds the first building it can afford.
        /// When it skips a unit building for lack of gold, it keeps that gold in reserve, so a cheaper building
        /// further down the list is built only if the AI could still pay for the unit building too.
        /// </summary>
        private WorldAiActionPlan? PlanEvolution(WorldState state, WorldPlayerId playerId, WorldAiMemory memory)
        {
            WorldPlayer player = state.Players[playerId];
            WorldResourceSet reserved = WorldResourceSet.Empty;

            foreach (WorldPlayerBuildingDefinitionId buildingId in EvolutionAiBuildOrder.GetOrder(player, state, Context.Engine))
            {
                WorldPlayerBuildingDefinition building = GetBuildingDefinition(buildingId);
                WorldConstructBuildingCommand command = new(playerId, buildingId);

                if (ResourceSetCalculator.CanAfford(player.Resources, ResourceSetCalculator.Add(reserved, building.Cost)) &&
                    !command.Execute(state, Context.Engine).Failed)
                {
                    int score = UtilityScore.InverseRatio(building.Cost.Gold, player.Resources.Gold).Score;

                    return MakePlan(score, command, memory);
                }

                if (building.Category == WorldPlayerBuildingCategory.Unit)
                {
                    reserved = ResourceSetCalculator.Add(reserved, building.Cost);
                }
            }

            return null;
        }
    }
}
