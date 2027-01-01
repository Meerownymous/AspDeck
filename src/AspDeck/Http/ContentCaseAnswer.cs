using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer with a status and the value, a text as it is and everything else as JSON.
/// </summary>
// An empty text gives no body.
public sealed class ContentCaseAnswer(int status) : ICaseAnswer
{
    private const string TEXT = "text/plain";
    private const string JSON = "application/json";

    public IResult Result<T>(T value) =>
        Enumerable
            .Repeat(value, 1)
            .OfType<string>()
            .Select(text =>
                text.Length > 0
                    ? Results.Text(text, TEXT, Encoding.UTF8, status)
                    : Results.StatusCode(status)
            ).Append(
                new DeclaredJsonResult<T>(value, status)
            ).First();

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(
            new ProducesResponseTypeMetadata(
                status,
                typeof(T),
                typeof(T) == typeof(string)
                    ? [TEXT]
                    : typeof(T) == typeof(object)
                        ? [JSON, TEXT]
                        : [JSON]
            )
        );
}
