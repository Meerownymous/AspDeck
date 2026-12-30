using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.CaseAnswer;

/// <summary>
/// Answer 200 with the given text.
/// </summary>
public sealed class TextCaseAnswer(string text) : ICaseAnswer
{
    public IResult Result<T>(T value) => Results.Text(text);

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(new ProducesResponseTypeMetadata(200, typeof(string), ["text/plain"]));
}
