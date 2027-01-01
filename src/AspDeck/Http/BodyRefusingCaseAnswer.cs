using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Http;

/// <summary>
/// Answer that refuses to send a body.
/// </summary>
// If the given answer describes a body, it throws when it is described.
public sealed class BodyRefusingCaseAnswer(ICaseAnswer inner) : ICaseAnswer
{
    public IResult Result<T>(T value) => inner.Result(value);

    public void Describe<T>(EndpointBuilder endpoint)
    {
        var metadataCountSnapshot = endpoint.Metadata.Count;
        inner.Describe<T>(endpoint);
        if (
            endpoint.Metadata
                .Skip(metadataCountSnapshot)
                .OfType<IProducesResponseTypeMetadata>()
                .SelectMany(answer =>
                    new[] { answer.Type }
                        .OfType<Type>()
                ).Any(body => body != typeof(void))
        )
            throw new InvalidOperationException(
                "Its method returns nothing, and its answer has a body. Name one without, such as NoContent204."
            );
    }
}
