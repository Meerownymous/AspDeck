namespace AspDeck.Scalar;

/// <summary>
/// One value.
/// </summary>
public interface IScalar<out T>
{
    /// <summary>
    /// The value.
    /// </summary>
    T Value();
}
