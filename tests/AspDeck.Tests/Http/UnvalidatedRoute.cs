using AspDeck.Route;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Http;

/// <summary>
/// Given route without the validation of ASP.NET.
/// </summary>
public sealed class UnvalidatedRoute(IRoute inner) : RouteEnvelope(
    inner.Configure,
    endpoints =>
        inner.Map(
            endpoints
                .MapGroup("")
                .DisableValidation()
        )
);
