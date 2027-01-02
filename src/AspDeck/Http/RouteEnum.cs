namespace AspDeck.Http;

/// <summary>
/// Enum value whose name is in a placeholder of the path.
/// </summary>
// The name has to be spelled exactly as in the enum.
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
