namespace AspDeck;

/// <summary>
/// Value that may be missing.
/// </summary>
public interface IOptional<TValue>
{
    /// <summary>
    /// Whether the value is there.
    /// </summary>
    bool Has();

    /// <summary>
    /// Runs the action if the value is there.
    /// </summary>
    IOptional<TValue> IfHas(Action<TValue> action);

    /// <summary>
    /// Runs the action if the value is missing.
    /// </summary>
    IOptional<TValue> IfNot(Action action);

    /// <summary>
    /// The value, or an exception if it is missing.
    /// </summary>
    TValue Out();
}