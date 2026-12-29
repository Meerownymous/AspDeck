using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a log without personal data.
/// </summary>
public static class PersonalDataSmarts
{
    /// <summary>
    /// Log that writes a value of one kind as the function shows it.
    /// </summary>
    public static LogWithoutPersonalData Showing<T>(this LogWithoutPersonalData log, Func<T, object> valueAsShown)
        where T : notnull =>
        new LogWithoutPersonalData(log, new ShownFields<T>(valueAsShown));
}
