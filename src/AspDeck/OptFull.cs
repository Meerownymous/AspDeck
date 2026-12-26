namespace AspDeck;

/// <summary>
/// Optional with a value.
/// </summary>
public sealed class OptFull<TValue>(Func<TValue> value) : IOptional<TValue>
{
    /// <summary>
    /// Optional with a value that is there already.
    /// </summary>
    public OptFull(TValue value) : this(() => value)
    { }
    
    private readonly Lazy<TValue> value = new(value);

    public bool Has() => true;

    public IOptional<TValue> IfHas(Action<TValue> action)
    {
        action(value.Value);
        return this;
    }

    public IOptional<TValue> IfNot(Action action) => this;

    public TValue Value() => value.Value;
    
}