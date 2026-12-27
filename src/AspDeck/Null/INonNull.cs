namespace AspDeck.Null;

/// <summary>
/// Value that is never null.
/// </summary>
public interface INonNull<out T>
{
    /// <summary>
    /// The value.
    /// </summary>
    T Value();
}
