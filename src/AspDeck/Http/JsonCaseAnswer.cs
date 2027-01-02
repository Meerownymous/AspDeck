using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer with a status and the value as JSON.
/// </summary>
// It only shows what the declared class of the value has.
public sealed class JsonCaseAnswer(int status) : ICaseAnswer
{
    public IResult Result<T>(T value) => new DeclaredJsonResult<T>(value, status);

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(new ProducesResponseTypeMetadata(status, typeof(T), ["application/json"]));
}
