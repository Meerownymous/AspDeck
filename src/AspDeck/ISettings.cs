namespace AspDeck;

/// <summary>
/// Settings of an app, each read by its name.
/// </summary>
// A colon leads into a nested object: Login:Secret.
public interface ISettings
{
    /// <summary>
    /// Value with this name, or an exception that names it.
    /// </summary>
    string Value(string name);

    /// <summary>
    /// Value with this name, or an exception if it is missing or of another form.
    /// </summary>
    T Value<T>(string name) where T : IParsable<T>;

    /// <summary>
    /// Value with this name, or the fallback if it is missing.
    /// </summary>
    // A value of another form still throws.
    T Value<T>(string name, T fallback) where T : IParsable<T>;

    /// <summary>
    /// Values of the list with this name, or an exception if it is missing or no list.
    /// </summary>
    T[] Values<T>(string name) where T : IParsable<T>;

    /// <summary>
    /// Values of the object with this name, each under its own name, or an exception if it is missing or no object.
    /// </summary>
    // An object with the names 0, 1, 2 counts as a list.
    IReadOnlyDictionary<string, T> ValueMap<T>(string name) where T : IParsable<T>;
}
