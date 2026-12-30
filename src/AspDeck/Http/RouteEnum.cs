namespace AspDeck.Http;

/// <summary>
/// Enum value whose name is in a placeholder of the path.
/// </summary>
// It reads a single name, spelled exactly as in the enum. Any other text, even a number, refuses the request with 400. If
// the path doesn't have the placeholder, it throws when its endpoint is built.
public sealed class RouteEnum<T>(string name) : RequestValueEnvelope<T>(
    new TextMappingRouteValue<T>(name, NameOrQuotedText)
)
    where T : struct, Enum
{
    private static string NameOrQuotedText(string text) =>
        Enum.GetNames<T>()
            .Contains(text)
                ? text
                : $"'{text}'";
}
