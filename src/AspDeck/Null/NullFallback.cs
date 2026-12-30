namespace AspDeck.Null;

/// <summary>
/// Result made from a value, or the fallback if the value is null.
/// </summary>
// A third-party API can return null.
#pragma warning disable SNIP1026_NullableSignature
public sealed class NullFallback<T, TResult>(T? value, Func<T, TResult> valueAsResult, Func<TResult> fallback) : INonNull<TResult>
#pragma warning restore SNIP1026_NullableSignature
{
    public TResult Value() =>
#pragma warning disable SNIP1016_NullLiteral
        value == null ? fallback() : valueAsResult(value);
#pragma warning restore SNIP1016_NullLiteral
}

/// <summary>
/// Given value, or the fallback if it is null.
/// </summary>
// A third-party API can return null.
#pragma warning disable SNIP1026_NullableSignature
public sealed class NullFallback<T>(T? value, Func<T> fallback) : INonNull<T>
#pragma warning restore SNIP1026_NullableSignature
{
    public T Value() =>
        new NullFallback<T, T>(value, given => given, fallback)
            .Value();
}
