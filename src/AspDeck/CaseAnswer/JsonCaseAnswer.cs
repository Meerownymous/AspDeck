using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer with a status and the value as JSON.
/// </summary>
public sealed class JsonCaseAnswer(int status) : ICaseAnswer
{
    public IResult Result<T>(T value) => Results.Json(value, statusCode: status);

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(new ProducesResponseTypeMetadata(status, typeof(T), ["application/json"]));
}
