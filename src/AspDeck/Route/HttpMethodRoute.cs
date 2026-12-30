using AspDeck.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AspDeck.Route;

/// <summary>
/// Route that gives one answer to one HTTP method.
/// </summary>
// It throws as it is mapped if the answer fails, or if ASP.NET cannot fill the parameters of its function.
// It throws too if it has no answer or several.
public sealed class HttpMethodRoute(string method, string pattern, IHttpAnswer[] answers) : RouteEnvelope(
    endpoints =>
    {
        var answer = SingleAnswer(method, pattern, answers);
        Configure(
            method,
            pattern,
            answer,
            endpoints.MapMethods(
                pattern,
                [method],
                VerifiedFunction(method, pattern, answer, endpoints.ServiceProvider)
            )
        );
    }
)
{
    /// <summary>
    /// Route that gives the answer.
    /// </summary>
    public HttpMethodRoute(string method, string pattern, IHttpAnswer answer) : this(
        method,
        pattern,
        new[] { answer }
    )
    { }

    /// <summary>
    /// Route that answers with the result of a function.
    /// </summary>
    public HttpMethodRoute(string method, string pattern, Delegate answer) : this(
        method,
        pattern,
        new AsHttpAnswer(answer)
    )
    { }

    private static IHttpAnswer SingleAnswer(string method, string pattern, IHttpAnswer[] answers) =>
        answers.Length switch
        {
            0 => throw new InvalidOperationException(
                $"The route {method} {pattern} has no answer. "
                + "Hand it a function, or name a method with .Taking(…).Responding(…)."
            ),
            1 => answers[0],
            _ => throw new InvalidOperationException(
                $"The route {method} {pattern} has several answers. Leave one of them."
            )
        };

    private static Delegate VerifiedFunction(
        string method,
        string pattern,
        IHttpAnswer answer,
        IServiceProvider services
    )
    {
        try
        {
            var function = answer.Function();
            RequestDelegateFactory.InferMetadata(
                function.Method,
                new RequestDelegateFactoryOptions
                {
                    ServiceProvider = services,
                    DisableInferBodyFromParameters = method is
                        "GET" or "DELETE" or "HEAD" or "OPTIONS" or "TRACE" or "CONNECT"
                }
            );
            return function;
        }
        catch (Exception exception)
        {
            throw BrokenRoute($"{method} {pattern}", exception);
        }
    }

    private static void Configure(
        string method,
        string pattern,
        IHttpAnswer answer,
        IEndpointConventionBuilder endpoint
    )
    {
        try
        {
            answer.Configure(
                new RouteHandlerBuilder([new RouteNamingConventionBuilder(method, endpoint)])
            );
        }
        catch (Exception exception)
        {
            throw BrokenRoute($"{method} {pattern}", exception);
        }
    }

    private static InvalidOperationException BrokenRoute(string methodAndPath, Exception exception) =>
        new($"The route {methodAndPath} cannot be built. {exception.Message}", exception);

    private sealed class RouteNamingConventionBuilder(string method, IEndpointConventionBuilder inner)
        : IEndpointConventionBuilder
    {
        public void Add(Action<EndpointBuilder> convention) =>
            inner.Add(
                RouteNamed(convention)
            );

        public void Finally(Action<EndpointBuilder> finallyConvention) =>
            inner.Finally(
                RouteNamed(finallyConvention)
            );

        private Action<EndpointBuilder> RouteNamed(Action<EndpointBuilder> convention) =>
            endpoint =>
            {
                var knownFilters = endpoint.FilterFactories.Count;
                try
                {
                    convention(endpoint);
                }
                catch (Exception exception)
                {
                    throw BrokenRoute(
                        MethodAndPath(endpoint),
                        exception
                    );
                }
                for (var index = knownFilters; index < endpoint.FilterFactories.Count; index++)
                    endpoint.FilterFactories[index] =
                        RouteNamed(endpoint.FilterFactories[index], endpoint);
            };

        private Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate> RouteNamed(
            Func<EndpointFilterFactoryContext, EndpointFilterDelegate, EndpointFilterDelegate> filterFactory,
            EndpointBuilder endpoint
        ) =>
            (context, next) =>
            {
                try
                {
                    return filterFactory(context, next);
                }
                catch (Exception exception)
                {
                    throw BrokenRoute(
                        MethodAndPath(endpoint),
                        exception
                    );
                }
            };

        private string MethodAndPath(EndpointBuilder endpoint) =>
            new[] { endpoint }
                .OfType<RouteEndpointBuilder>()
                .Select(route => $"{method} {route.RoutePattern.RawText}")
                .Single();
    }
}
