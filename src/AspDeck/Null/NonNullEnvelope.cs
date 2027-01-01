namespace AspDeck.Null;

/// <summary>
/// Value that the given function returns.
/// </summary>
public abstract class NonNullEnvelope<T>(Func<T> value) : INonNull<T>
{
    public T Value() => value();
}
