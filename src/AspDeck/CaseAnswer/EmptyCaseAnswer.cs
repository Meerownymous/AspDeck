using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.CaseAnswer;

/// <summary>
/// Answer with a status and no body.
/// </summary>
public sealed class EmptyCaseAnswer(int status) : ICaseAnswer
{
    public IResult Result<T>(T value) => Results.StatusCode(status);

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(new ProducesResponseTypeMetadata(status, typeof(void)));
}
