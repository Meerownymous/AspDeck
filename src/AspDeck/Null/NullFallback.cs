namespace AspDeck.Null;

/// <summary>
/// Result made of a value, or the fallback for null.
/// </summary>
// A third-party API answers null.
#pragma warning disable STRICT1026
public sealed class NullFallback<T, TResult>(T? value, Func<T, TResult> valueAsResult, Func<TResult> fallback) : INonNull<TResult>
#pragma warning restore STRICT1026
{
    public TResult Value() =>
        // A third-party API answers null where it has no value.
#pragma warning disable STRICT1016
        value == null ? fallback() : valueAsResult(value);
#pragma warning restore STRICT1016
}

/// <summary>
/// Given value, or the fallback for null.
/// </summary>
// A third-party API answers null.
#pragma warning disable STRICT1026
public sealed class NullFallback<T>(T? value, Func<T> fallback) : INonNull<T>
#pragma warning restore STRICT1026
{
    public T Value() =>
        new NullFallback<T, T>(value, given => given, fallback)
            .Value();
}
