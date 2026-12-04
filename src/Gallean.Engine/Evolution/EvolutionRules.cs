using System.Collections.Immutable;

namespace Gallean.Engine;

/// <summary>
/// Settings of the Evolution game mode. The mode is on when <see cref="GlobalVariables.Evolution"/> is set,
/// and every Evolution rule is a no-op when it is <c>null</c>, so upstream behaviour is unchanged.
/// </summary>
public sealed record EvolutionRules
{
    /// <summary>
    /// Environment variable that turns the mode off when set to <c>0</c>, <c>off</c> or <c>false</c>.
    /// </summary>
    public const string EnvironmentVariable = "GALLEAN_EVOLUTION";

    public static EvolutionRules Default { get; } = new();

    /// <summary>
    /// Gold each owned city pays per turn, by city level (index 0 is level 1). Levels past the end use the last value.
    /// Rioting cities pay nothing. The amount is scaled by difficulty like the rest of the income.
    /// </summary>
    public ImmutableArray<int> CityGoldIncomeByLevel { get; init; } = [20, 40, 60, 80, 100];

    /// <summary>
    /// Extra gold, in percent of their income, that AI players get per difficulty. Replaces the free experience
    /// the AI gets on harder difficulties without the mode.
    /// </summary>
    public int AiBonusGoldPercentEasy { get; init; } = 0;
    public int AiBonusGoldPercentAverage { get; init; } = 25;
    public int AiBonusGoldPercentHard { get; init; } = 50;
    public int AiBonusGoldPercentVeryHard { get; init; } = 75;

    public int GetAiBonusGoldPercent(WorldDifficulty difficulty)
    {
        return difficulty switch
        {
            WorldDifficulty.Easy => AiBonusGoldPercentEasy,
            WorldDifficulty.Average => AiBonusGoldPercentAverage,
            WorldDifficulty.Hard => AiBonusGoldPercentHard,
            WorldDifficulty.VeryHard => AiBonusGoldPercentVeryHard
        };
    }

    public int GetCityGoldIncome(int cityLevel)
    {
        if (CityGoldIncomeByLevel.IsDefaultOrEmpty || cityLevel < 1)
        {
            return 0;
        }

        return CityGoldIncomeByLevel[Math.Min(cityLevel, CityGoldIncomeByLevel.Length) - 1];
    }

    public static EvolutionRules? FromEnvironment()
    {
        string? value = Environment.GetEnvironmentVariable(EnvironmentVariable)?.Trim();

        if (string.Equals(value, "0", StringComparison.Ordinal) ||
            string.Equals(value, "off", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Default;
    }
}
