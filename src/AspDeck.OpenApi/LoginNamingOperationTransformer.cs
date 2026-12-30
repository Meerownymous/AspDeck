using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that says which login a route needs, by its name in ASP.NET.
/// </summary>
// Such a route can also answer 401, and 403 if it asks for more than the login.
public sealed class LoginNamingOperationTransformer : IOpenApiOperationTransformer
{
    public async Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancel
    )
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        var loginNames = await LoginNames(metadata, context.ApplicationServices);
        if (loginNames.Length > 0)
        {
            operation.Security =
                loginNames
                    .Select(name =>
                        new OpenApiSecurityRequirement
                        {
                            [new OpenApiSecuritySchemeReference(name, context.Document)] = []
                        }
                    ).ToList();
            foreach (
                var responses in
                new[] { operation.Responses }
                    .OfType<OpenApiResponses>()
            )
                AddRefusals(responses, metadata);
        }
    }

    private static void AddRefusals(OpenApiResponses responses, IList<object> metadata)
    {
        responses.TryAdd("401", new OpenApiResponse { Description = "The login is missing or wrong." });
        if (AsksForMore(metadata))
            responses.TryAdd("403", new OpenApiResponse { Description = "The user has no access." });
    }

    private static async Task<string[]> LoginNames(IList<object> metadata, IServiceProvider services)
    {
        var closedNames =
            metadata
                .OfType<ILogin>()
                .SelectMany(login => login.Schemes())
                .ToArray();
        return
            IsForEveryone(metadata)
                ? []
                : closedNames.Length > 0
                    ? closedNames
                    : await PolicyLoginNames(metadata, services);
    }

    private static bool IsForEveryone(IList<object> metadata) =>
        metadata
            .OfType<IAllowAnonymous>()
            .Any()
        || metadata
            .OfType<Opened>()
            .Select(opened => opened.NeedsLogin is false)
            .LastOrDefault();

    private static async Task<string[]> PolicyLoginNames(IList<object> metadata, IServiceProvider services)
    {
        var policy =
            await AuthorizationPolicy.CombineAsync(
                services.GetRequiredService<IAuthorizationPolicyProvider>(),
                metadata.OfType<IAuthorizeData>(),
                metadata
                    .OfType<AuthorizationPolicy>()
                    .Concat(
                        RequirementPolicies(metadata)
                    )
            );
        var appNames =
            await new AppSchemes(services)
                .Except(
                    services
                        .GetServices<ClosedSchemes>()
                        .SelectMany(schemes => schemes.Names)
                        .ToAsyncEnumerable()
                ).ToArrayAsync();
        return
            new[] { policy }
                .OfType<AuthorizationPolicy>()
                .SelectMany(rule => rule.AuthenticationSchemes.Count > 0 ? rule.AuthenticationSchemes : appNames)
                .ToArray();
    }

    private static IEnumerable<AuthorizationPolicy> RequirementPolicies(IList<object> metadata) =>
        metadata
            .OfType<IAuthorizationRequirementData>()
            .Select(data =>
                data
                    .GetRequirements()
                    .ToArray()
            ).Where(requirements => requirements.Length > 0)
            .Select(requirements => new AuthorizationPolicy(requirements, []));

    private static bool AsksForMore(IList<object> metadata) =>
        metadata
            .OfType<Opened>()
            .Concat<object>(metadata.OfType<IAuthorizeData>())
            .Concat(metadata.OfType<IAuthorizationRequirementData>())
            .Any();
}
