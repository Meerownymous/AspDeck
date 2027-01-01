using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Http;

/// <summary>
/// Value that ASP.NET reads for a function's parameter.
/// </summary>
// It refuses the same requests that ASP.NET refuses for the function, with the same status. The errors of an invalid value
// are already in the response. If two values take the body, it throws when its endpoint is built.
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
            var parameter = InferredParameter(keepAsFunction, builder.ApplicationServices);
            RefuseSecondBody(builder.Metadata, parameter.Inferred.EndpointMetadata);
            describe(builder, parameter.Inferred.EndpointMetadata);
            builder.Metadata.Add(parameter);
        });
        conventions.Finally(builder =>
        {
            var parameter =
                builder.Metadata
                    .OfType<UnreadParameter>()
                    .First(unread => unread.KeepAsFunction == keepAsFunction);
            builder.Metadata.Remove(parameter);
            builder.Metadata.Add(
                new ParameterReading(
                    keepAsFunction,
                    ValidatedReading(parameter, builder)
                )
            );
        });
    }
)
{
    /// <summary>
    /// Value with the same description as the function's parameter.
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
            new[] { known, added }
                .All(metadata =>
                    metadata
                        .OfType<IAcceptsMetadata>()
                        .Any()
                )
        )
            throw new InvalidOperationException("It takes the body twice. Take one record with all its values.");
    }

    private static UnreadParameter InferredParameter(
        Func<Action<HttpContext, T>, Delegate> keepAsFunction,
        IServiceProvider services
    )
    {
        var function = keepAsFunction((request, value) => request.Features.Set(new KeptParameter([value])));
        var endpoint =
            new RouteEndpointBuilder(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse("/"),
                0
            ) { ApplicationServices = services };
        var options =
            new RequestDelegateFactoryOptions
            {
                ServiceProvider = services,
                ThrowOnBadRequest =
                    services
                        .GetRequiredService<IOptions<RouteHandlerOptions>>()
                        .Value.ThrowOnBadRequest,
                EndpointBuilder = endpoint
            };
        return
            new UnreadParameter(
                keepAsFunction,
                function,
                endpoint,
                options,
                RequestDelegateFactory.InferMetadata(function.Method, options)
            );
    }

    private static RequestDelegate ValidatedReading(UnreadParameter parameter, EndpointBuilder endpoint)
    {
        foreach (var filter in new ValidationFilters(parameter.Function.Method, endpoint))
            parameter.Endpoint.FilterFactories.Add(filter);
        return
            RequestDelegateFactory.Create(
                parameter.Function,
                parameter.Options,
                parameter.Inferred
            ).RequestDelegate;
    }

    private sealed record KeptParameter(T[] Values);

    private sealed record UnreadParameter(
        Func<Action<HttpContext, T>, Delegate> KeepAsFunction,
        Delegate Function,
        EndpointBuilder Endpoint,
        RequestDelegateFactoryOptions Options,
        RequestDelegateMetadataResult Inferred
    );

    private sealed record ParameterReading(
        Func<Action<HttpContext, T>, Delegate> KeepAsFunction,
        RequestDelegate Read
    );
}
