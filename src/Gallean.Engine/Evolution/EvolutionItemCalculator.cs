namespace Gallean.Engine;

/// <summary>
/// Evolution mode: orbs and talismans are never used up. An orb still works once per battle;
/// a talisman can be used on every turn of the battle.
/// </summary>
internal static class EvolutionItemCalculator
{
    public static bool IsReusableInBattle(ItemDefinition definition, GlobalVariables globals)
    {
        return globals.Evolution is not null && definition.Category == ItemCategory.Talisman;
    }

    public static bool IsKeptAfterUse(ItemDefinition definition, GlobalVariables globals)
    {
        return globals.Evolution is not null && definition.Category is ItemCategory.Orb or ItemCategory.Talisman;
    }
}
