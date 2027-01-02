namespace AspDeck.Scalar;

/// <summary>
/// Value that the given function returns.
/// </summary>
public abstract class ScalarEnvelope<T>(Func<T> value) : IScalar<T>
{
    public T Value() => value();
}
