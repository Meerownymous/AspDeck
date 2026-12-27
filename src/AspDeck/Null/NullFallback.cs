namespace AspDeck.Null;

/// <summary>
/// Result made of a value, or the fallback for null.
/// </summary>
public sealed class NullFallback<T, TResult>(T? value, Func<T, TResult> valueAsResult, Func<TResult> fallback) : INonNull<TResult>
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
public sealed class NullFallback<T>(T? value, Func<T> fallback) : INonNull<T>
{
    public T Value() =>
        new NullFallback<T, T>(value, given => given, fallback)
            .Value();
}
