using AspDeck.Http;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class ValidationFiltersTests
{
    [Fact]
    public async Task HoldsNoFilterOfTheEndpointItself()
    {
        using var app = new TestedApp(new ParameterValidation());
        await app.StartAsync();
        var endpoint =
            new RouteEndpointBuilder(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse("/"),
                0
            ) { ApplicationServices = app.Services };
        endpoint.FilterFactories.Add((_, next) => next);
        endpoint.FilterFactories.Add((_, next) => next);

        Assert.Single(new ValidationFilters(endpoint));
    }

    [Fact]
    public async Task IsEmptyWithoutValidation()
    {
        using var app = new TestedApp();
        await app.StartAsync();

        Assert.Empty(
            new ValidationFilters(
                new RouteEndpointBuilder(
                    _ => Task.CompletedTask,
                    RoutePatternFactory.Parse("/"),
                    0
                ) { ApplicationServices = app.Services }
            )
        );
    }
}
