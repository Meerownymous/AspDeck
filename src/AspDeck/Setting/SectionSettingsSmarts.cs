namespace AspDeck.Setting;

/// <summary>
/// Smarts that narrow settings to a section.
/// </summary>
public static class SectionSettingsSmarts
{
    /// <summary>
    /// Settings below the given name.
    /// </summary>
    public static ISettings Section(this ISettings settings, string name) => new SectionSettings(name, settings);
}
