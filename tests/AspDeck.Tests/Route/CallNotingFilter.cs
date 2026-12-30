using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Route;

/// <summary>
/// Filter that notes the arguments of each call and its result in the given queue.
/// </summary>
public sealed class CallNotingFilter(string name, ConcurrentQueue<string> notes) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext call,
        EndpointFilterDelegate next
    )
    {
        notes.Enqueue($"{name} starts with {string.Join(", ", call.Arguments)}");
        var result = await next(call);
        notes.Enqueue($"{name} ends with {result}");
        return result;
    }
}
