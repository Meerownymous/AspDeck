using AspDeck.Feature;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.OpenApi;

/// <summary>
/// Description of the routes of an app at /openapi.json, in the format OpenAPI.
/// </summary>
// It names all routes, closed ones too, but none that a login brings along.
// Whoever may use this route may read it: everyone, or inside a Closed the callers of its login.
public sealed class OpenApiRoute(params IFeature<OpenApiOptions>[] features) : RouteEnvelope(
    builder => AddDescription(builder, new JoinedFeature<OpenApiOptions>(features)),
    endpoints =>
        endpoints
            .MapOpenApi(PATH)
            .WithMetadata(new PathOwner("the description of the API"))
)
{
    private const string PATH = "/openapi.json";

    private static void AddDescription(WebApplicationBuilder builder, IFeature<OpenApiOptions> feature)
    {
        if (builder.Services.All(service => typeof(OpenApiRoute).Equals(service.ServiceKey) is false))
        {
            builder.Services
                .AddKeyedSingleton<string>(typeof(OpenApiRoute), PATH)
                .AddOpenApi(DescribeRoutes);
        }
        builder.Services.AddOpenApi(options => feature.Configure(options, builder.Environment));
    }

    private static void DescribeRoutes(OpenApiOptions options)
    {
        options.ShouldInclude = IsOfApp;
        options
            .AddSchemaTransformer(new TextOmittingSchemaTransformer())
            .AddOperationTransformer(new LoginNamingOperationTransformer())
            .AddDocumentTransformer(new LoginDescribingDocumentTransformer())
            .AddDocumentTransformer(new ValueCompletingDocumentTransformer())
            .AddDocumentTransformer(new OperationNamingDocumentTransformer())
            .AddDocumentTransformer(new PathJoiningDocumentTransformer());
    }

    private static bool IsOfApp(ApiDescription route) =>
        route.ActionDescriptor.EndpointMetadata
            .OfType<ClosedSchemes>()
            .Any() is false;
}
