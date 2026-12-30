using System.Text.RegularExpressions;
using AspDeck.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that explains how a caller uses each login the routes need.
/// </summary>
// A login that is not a cookie and has no HttpAuthenticationScheme is described as a value in the Authorization header.
// Each login gets a short name, such as BasicAuthLogin, and the second one of the same kind is called BasicAuthLogin2.
public sealed class LoginDescribingDocumentTransformer : IOpenApiDocumentTransformer
{
    public async Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancel
    )
    {
        var operations = ClosedOperations(document);
        var shortNames =
            ShortNames(
                await AskedLoginNames(operations, context.ApplicationServices)
            );
        foreach (var (loginName, shortName) in shortNames)
            document.AddComponent(
                shortName,
                await SecurityScheme(loginName, context.ApplicationServices)
            );
        foreach (var operation in operations)
            operation.Security = RenamedRequirements(operation, shortNames, document);
    }

    private static OpenApiOperation[] ClosedOperations(OpenApiDocument document) =>
        new DescribedOperations(document)
            .Select(described => described.Operation)
            .Where(operation => operation.Security is { Count: > 0 })
            .ToArray();

    private static async Task<string[]> AskedLoginNames(OpenApiOperation[] operations, IServiceProvider services)
    {
        var schemes = await Task.WhenAll(
            services
                .GetServices<IAuthenticationSchemeProvider>()
                .Select(provider => provider.GetAllSchemesAsync())
        );
        return
            operations
                .SelectMany(Requirements)
                .SelectMany(requirement => requirement.Keys)
                .Select(login => $"{login.Reference.Id}")
                .Intersect(
                    schemes
                        .SelectMany(known => known)
                        .Select(scheme => scheme.Name)
                ).ToArray();
    }

    private static IEnumerable<OpenApiSecurityRequirement> Requirements(OpenApiOperation operation) =>
        new[] { operation.Security }
            .OfType<IList<OpenApiSecurityRequirement>>()
            .SelectMany(requirements => requirements);

    private static Dictionary<string, string> ShortNames(string[] loginNames) =>
        loginNames
            .Zip(
                new UniqueNames(
                    loginNames.Select(name =>
                        new Regex("[^A-Za-z0-9._-]")
                            .Replace(
                                name.Split(' ')[0],
                                "_"
                            )
                    )
                )
            ).ToDictionary(names => names.First, names => names.Second);

    private static async Task<OpenApiSecurityScheme> SecurityScheme(string loginName, IServiceProvider services)
    {
        var cookieNames = await CookieNames(loginName, services);
        return
            services
                .GetServices<HttpAuthenticationScheme>()
                .Where(http => http.LoginName == loginName)
                .Select(http => new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = http.Scheme })
                .Concat(
                    cookieNames.Select(cookie =>
                        new OpenApiSecurityScheme
                        {
                            Type = SecuritySchemeType.ApiKey,
                            In = ParameterLocation.Cookie,
                            Name = cookie
                        }
                    )
                ).FirstOrDefault(
                    new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Header,
                        Name = "Authorization"
                    }
                );
    }

    private static async Task<string[]> CookieNames(string loginName, IServiceProvider services) =>
        new[]
            {
                await services
                    .GetRequiredService<IAuthenticationSchemeProvider>()
                    .GetSchemeAsync(loginName)
            }.OfType<AuthenticationScheme>()
            .Where(scheme => scheme.HandlerType == typeof(CookieAuthenticationHandler))
            .Select(scheme =>
                services
                    .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
                    .Get(scheme.Name)
                    .Cookie.Name
            ).OfType<string>()
            .ToArray();

    private static List<OpenApiSecurityRequirement> RenamedRequirements(
        OpenApiOperation operation,
        Dictionary<string, string> shortNames,
        OpenApiDocument document
    ) =>
        Requirements(operation)
            .Select(requirement =>
                {
                    var renamed = new OpenApiSecurityRequirement();
                    foreach (var (login, scopes) in requirement)
                        renamed[
                            new OpenApiSecuritySchemeReference(
                                shortNames.GetValueOrDefault($"{login.Reference.Id}", $"{login.Reference.Id}"),
                                document
                            )
                        ] = scopes;
                    return renamed;
                }
            ).ToList();
}
