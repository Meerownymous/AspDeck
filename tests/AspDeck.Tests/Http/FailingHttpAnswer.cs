using AspDeck.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Answer that throws at the given moment.
/// </summary>
public sealed class FailingHttpAnswer(string moment) : HttpAnswerEnvelope(
    () =>
    {
        ThrowAt("function", moment);
        return () => "orders";
    },
    endpoint =>
    {
        ThrowAt("configuration", moment);
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(_ => ThrowAt("convention", moment));
        endpoint.AddEndpointFilterFactory((_, next) =>
        {
            ThrowAt("filter", moment);
            return next;
        });
        conventions.Finally(_ => ThrowAt("last convention", moment));
    }
)
{
    private static void ThrowAt(string reached, string moment)
    {
        if (reached == moment)
            throw new InvalidOperationException($"The {moment} fails.");
    }
}
