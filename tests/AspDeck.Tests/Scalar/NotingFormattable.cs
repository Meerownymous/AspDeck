namespace AspDeck.Tests.Scalar;

/// <summary>
/// Value that notes each text made of it.
/// </summary>
public sealed class NotingFormattable(List<string> texts) : IFormattable
{
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        texts.Add("text");
        return "value";
    }
}
