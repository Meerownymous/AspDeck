using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a redacted log.
/// </summary>
public static class RedactedLogSmarts
{
    /// <summary>
    /// Log that writes a value of one kind as the function shows it.
    /// </summary>
    public static RedactedLog Showing<T>(this RedactedLog log, Func<T, object> valueAsShown)
        where T : notnull =>
        new RedactedLog(log, new ShownFields<T>(valueAsShown));
}
