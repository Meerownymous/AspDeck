using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// Answer with a status and the value as JSON.
/// </summary>
// A derived value only shows what its declared class has, as in the description.
public sealed class JsonCaseAnswer(int status) : ICaseAnswer
{
    public IResult Result<T>(T value) => new DeclaredJsonResult<T>(value, status);

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(new ProducesResponseTypeMetadata(status, typeof(T), ["application/json"]));
}
