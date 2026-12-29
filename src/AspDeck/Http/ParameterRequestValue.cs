using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Http;

/// <summary>
/// Value that ASP.NET reads for the parameter of a function.
/// </summary>
// The function hands its parameter to the given one, together with the request:
// keep => (User user, HttpContext request) => keep(request, user)
// It refuses the requests that ASP.NET refuses for the function, with the same status.
public sealed class ParameterRequestValue<T>(
    Func<Action<HttpContext, T>, Delegate> keepAsFunction,
    Action<EndpointBuilder, IEnumerable<object>> describe
) : RequestValueEnvelope<T>(
    async request =>
    {
        request.Features.Set(new KeptParameter([]));
        foreach (var reading in Readings(request, keepAsFunction))
            await reading.Read(request);
        return
            request.Features.GetRequiredFeature<KeptParameter>().Values is [var value]
                ? value
                : new RefusedRequest(request.Response.StatusCode);
    },
    endpoint =>
    {
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(builder =>
        {
            var reading = Reading(keepAsFunction, builder.ApplicationServices);
            describe(builder, reading.EndpointMetadata);
            builder.Metadata.Add(new ParameterReading(keepAsFunction, reading.RequestDelegate));
        });
    }
)
{
    /// <summary>
    /// Value described as the parameter of the function.
    /// </summary>
    public ParameterRequestValue(Func<Action<HttpContext, T>, Delegate> keepAsFunction) : this(
        keepAsFunction,
        (endpoint, metadata) =>
        {
            foreach (var part in metadata)
                endpoint.Metadata.Add(part);
        }
    )
    { }

    private static IEnumerable<ParameterReading> Readings(
        HttpContext request,
        Func<Action<HttpContext, T>, Delegate> keepAsFunction
    ) =>
        request.GetEndpoint() is { } endpoint
            ? endpoint.Metadata
                .GetOrderedMetadata<ParameterReading>()
                .Where(reading => reading.KeepAsFunction == keepAsFunction)
                .Take(1)
            : [];

    private static RequestDelegateResult Reading(
        Func<Action<HttpContext, T>, Delegate> keepAsFunction,
        IServiceProvider services
    ) =>
        RequestDelegateFactory.Create(
            keepAsFunction((request, value) => request.Features.Set(new KeptParameter([value]))),
            new RequestDelegateFactoryOptions
            {
                ServiceProvider = services,
                ThrowOnBadRequest =
                    services
                        .GetRequiredService<IOptions<RouteHandlerOptions>>()
                        .Value.ThrowOnBadRequest
            }
        );

    private sealed record KeptParameter(T[] Values);

    private sealed record ParameterReading(
        Func<Action<HttpContext, T>, Delegate> KeepAsFunction,
        RequestDelegate Read
    );
}
