using AspDeck.Http;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Http;

/// <summary>
/// Answer that behaves like the given one, but without the validation of ASP.NET.
/// </summary>
public sealed class UnvalidatedHttpAnswer(IHttpAnswer inner) : HttpAnswerEnvelope(
    inner.Function,
    endpoint =>
    {
        inner.Configure(endpoint);
        endpoint.DisableValidation();
    }
);
