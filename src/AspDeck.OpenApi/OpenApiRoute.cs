using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Primitives;

namespace AspDeck.OpenApi;

/// <summary>
/// Description of the routes next to it, at /openapi.json in the OpenAPI format.
/// </summary>
// In a RouteGroup, it only has the routes of that group. A route is left out if a reader may not call it, such as one in
// another Closed, unless a Described names it. Anyone who may use this route may read the description: everyone, or inside
// a Closed only callers with its login.
public sealed class OpenApiRoute(params IFeature<OpenApiOptions>[] features) : RouteEnvelope(
    new DescribingRoute(
        new JoinedFeature<OpenApiOptions>(features)
    )
)
{
    private const string PATH = "/openapi.json";
    private const string DOCUMENT_NAME = "documentName";

    private sealed class DescribingRoute(IFeature<OpenApiOptions> feature) : RouteEnvelope(
        builder => AddDescription(builder, feature),
        endpoints =>
            endpoints
                .MapOpenApi(PATH)
                .WithMetadata(new PathOwner("the description of the API"))
                .Finally(endpoint =>
                    PrepareRequests(
                        endpoint,
                        endpoints.ServiceProvider.GetRequiredKeyedService<string>(feature)
                    )
                )
    )
    {
        private static void AddDescription(WebApplicationBuilder builder, IFeature<OpenApiOptions> feature)
        {
            if (builder.Services.All(service => feature.Equals(service.ServiceKey) is false))
            {
                var name = $"{Guid.NewGuid()}";
                builder.Services
                    .AddHttpContextAccessor()
                    .AddKeyedSingleton<string>(feature, name)
                    .AddOpenApi(
                        name,
                        options =>
                        {
                            DescribeRoutes(options, $"{builder.Environment.ApplicationName} | v1");
                            feature.Configure(options, builder.Environment);
                        }
                    ).AddOptions<OpenApiOptions>(name)
                    .PostConfigure<IHttpContextAccessor>(LeaveOutUnreadable);
                builder.Services.TryAddKeyedSingleton<ApiDescriptionGroupCollection>(
                    typeof(ReadableRoutes),
                    (services, _) =>
                        services
                            .GetRequiredService<IApiDescriptionGroupCollectionProvider>()
                            .ApiDescriptionGroups
                );
            }
        }

        private static void DescribeRoutes(OpenApiOptions options, string title)
        {
            options.ShouldInclude = IsOfApp;
            options
                .AddSchemaTransformer(new TextOmittingSchemaTransformer())
                .AddOperationTransformer(new LoginNamingOperationTransformer())
                .AddOperationTransformer(new EnumNamingOperationTransformer())
                .AddDocumentTransformer((document, _, _) =>
                    {
                        document.Info.Title = title;
                        return Task.CompletedTask;
                    }
                ).AddDocumentTransformer(new LoginDescribingDocumentTransformer())
                .AddDocumentTransformer(new ValueCompletingDocumentTransformer())
                .AddDocumentTransformer(new OperationNamingDocumentTransformer())
                .AddDocumentTransformer(new PathJoiningDocumentTransformer());
        }

        private static bool IsOfApp(ApiDescription route) =>
            route.ActionDescriptor.EndpointMetadata
                .OfType<ClosedSchemes>()
                .Any() is false;

        private static void LeaveOutUnreadable(OpenApiOptions options, IHttpContextAccessor accessor)
        {
            var isChosen = options.ShouldInclude;
            options.ShouldInclude = route =>
                new[] { accessor.HttpContext }
                    .OfType<HttpContext>()
                    .SelectMany(request => new[] { request.Items[typeof(ReadableRoutes)] })
                    .OfType<HashSet<ApiDescription>>()
                    .Any(readableRoutes => readableRoutes.Contains(route))
                && isChosen(route);
        }

        private static void PrepareRequests(EndpointBuilder endpoint, string documentName)
        {
            foreach (
                var answer in
                new[] { endpoint.RequestDelegate }
                    .OfType<RequestDelegate>()
            )
                endpoint.RequestDelegate = async request =>
                {
                    AddDocumentName(request, documentName);
                    request.Items[typeof(ReadableRoutes)] =
                        await new ReadableRoutes(request)
                            .ToHashSetAsync(cancellationToken: request.RequestAborted);
                    await answer(request);
                };
        }

        private static void AddDocumentName(HttpContext request, string documentName) =>
            request.Features.Set<IQueryFeature>(
                new QueryFeature(
                    new QueryCollection(
                        new Dictionary<string, StringValues>(
                            request.Request.Query,
                            StringComparer.OrdinalIgnoreCase
                        ) { [DOCUMENT_NAME] = documentName }
                    )
                )
            );
    }
}
