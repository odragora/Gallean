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
