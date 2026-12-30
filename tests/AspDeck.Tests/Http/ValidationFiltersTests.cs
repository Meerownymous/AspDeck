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
        var function = (NewParcel parcel) => parcel;
        using var app = new TestedApp();
        await app.StartAsync();
        var endpoint =
            new RouteEndpointBuilder(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse("/"),
                0
            ) { ApplicationServices = app.Services };
        endpoint.FilterFactories.Add((_, next) => next);
        endpoint.FilterFactories.Add((_, next) => next);

        Assert.Single(new ValidationFilters(function.Method, endpoint));
    }

    [Fact]
    public async Task IsEmptyWithoutRule()
    {
        var function = (string note) => note;
        using var app = new TestedApp();
        await app.StartAsync();

        Assert.Empty(
            new ValidationFilters(
                function.Method,
                new RouteEndpointBuilder(
                    _ => Task.CompletedTask,
                    RoutePatternFactory.Parse("/"),
                    0
                ) { ApplicationServices = app.Services }
            )
        );
    }

    [Fact]
    public async Task IsEmptyIfTheEndpointDisablesValidation()
    {
        var function = (NewParcel parcel) => parcel;
        using var app = new TestedApp();
        await app.StartAsync();
        var endpoint =
            new RouteEndpointBuilder(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse("/"),
                0
            ) { ApplicationServices = app.Services };
        endpoint.Metadata.Add(new UncheckedMetadata());

        Assert.Empty(new ValidationFilters(function.Method, endpoint));
    }
}
