using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Http;

/// <summary>
/// Value that ASP.NET reads for the parameter of a function.
/// </summary>
// It refuses the requests that ASP.NET refuses for the function, with the same status.
// It throws as its endpoint is built if two values take the body.
public sealed class ParameterRequestValue<T>(
    Func<Action<HttpContext, T>, Delegate> keepAsFunction,
    Action<EndpointBuilder, IEnumerable<object>> describe
) : RequestValueEnvelope<T>(
    async request =>
    {
        request.Features.Set(new KeptParameter([]));
        await ReadingOrThrow(request, keepAsFunction)
            .Read(request);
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
            RefuseSecondBody(builder.Metadata, reading.EndpointMetadata);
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

    private static ParameterReading ReadingOrThrow(
        HttpContext request,
        Func<Action<HttpContext, T>, Delegate> keepAsFunction
    ) =>
        new[] { request.GetEndpoint() }
            .OfType<Endpoint>()
            .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<ParameterReading>())
            .Where(reading => reading.KeepAsFunction == keepAsFunction)
            .Take(1)
            .ToArray() is [var known]
                ? known
                : throw new InvalidOperationException(
                    "The endpoint does not know this value. Call its Configure in the one of the value around it."
                );

    private static void RefuseSecondBody(IEnumerable<object> known, IEnumerable<object> added)
    {
        if (
            new[] { known, added }.All(metadata =>
                metadata
                    .OfType<IAcceptsMetadata>()
                    .Any()
            )
        )
            throw new InvalidOperationException("It takes the body twice. Take one record with all its values.");
    }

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
