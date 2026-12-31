namespace AspDeck.Setting;

/// <summary>
/// Smarts that limit settings to a range of numbers.
/// </summary>
public static class RangedSettingsSmarts
{
    /// <summary>
    /// Settings that refuse a number below the first or above the second given one.
    /// </summary>
    public static ISettings Ranged(this ISettings settings, double min, double max) =>
        new RangedSettings(min, max, settings);
}
