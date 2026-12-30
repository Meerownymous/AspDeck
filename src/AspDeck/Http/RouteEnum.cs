namespace AspDeck.Http;

/// <summary>
/// Value of an enum, named at a placeholder of the path.
/// </summary>
// It reads one name as the enum spells it. Any other text refuses the request with 400, a number too.
// It throws as its endpoint is built if the path lacks the placeholder.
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
