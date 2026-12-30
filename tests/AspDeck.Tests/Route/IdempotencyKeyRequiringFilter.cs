using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Route;

/// <summary>
/// Filter that refuses a request without the header Idempotency-Key.
/// </summary>
public sealed class IdempotencyKeyRequiringFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext call,
        EndpointFilterDelegate next
    ) =>
        call.HttpContext.Request.Headers.ContainsKey("Idempotency-Key")
            ? await next(call)
            : TypedResults.BadRequest("The key is missing.");
}
