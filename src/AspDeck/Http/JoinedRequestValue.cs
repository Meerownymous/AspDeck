using Microsoft.AspNetCore.Http;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Two values of a request combined into one.
/// </summary>
// If the first value refuses the request, the second one isn't read.
public sealed class JoinedRequestValue<T0, T1>(
    IRequestValue<T0> first,
    IRequestValue<T1> second
) : RequestValueEnvelope<(T0, T1)>(
    async request =>
    {
        var taken = await first.Value(request);
        return
            await taken.Match(
                value => WithFirst(value, second, request),
                refused => Task.FromResult<OneOf<(T0, T1), RefusedRequest>>(refused)
            );
    },
    endpoint =>
    {
        first.Configure(endpoint);
        second.Configure(endpoint);
    }
)
{
    private static async Task<OneOf<(T0, T1), RefusedRequest>> WithFirst(
        T0 first,
        IRequestValue<T1> second,
        HttpContext request
    ) =>
        (await second.Value(request))
            .Match<OneOf<(T0, T1), RefusedRequest>>(
                value => (first, value),
                refused => refused
            );
}
