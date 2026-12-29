using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Controllers of ASP.NET as a route.
/// </summary>
public sealed class ControllersRoute() : RouteEnvelope(
    builder =>
        builder.Services
            .AddControllers()
            .AddApplicationPart(typeof(ShopController).Assembly),
    endpoints => endpoints.MapControllers()
);
