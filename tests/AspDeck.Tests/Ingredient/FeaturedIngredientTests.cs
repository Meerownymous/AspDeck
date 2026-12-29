using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class FeaturedIngredientTests
{
    [Fact]
    public void ActsOnItsOwnIngredientAlone()
    {
        var shop = new FeatureOwner<CorsPolicy>("shop");
        var office = new FeatureOwner<CorsPolicy>("office");
        using var app =
            new TestedApp(
                new FeaturedIngredient<CorsPolicy>(
                    "NoCookies",
                    new AsIngredient(builder => builder.Services.AddSingleton(shop)),
                    new NoCookies()
                ),
                new AsIngredient(builder => builder.Services.AddSingleton(office))
            );
        var shopPolicy = new CorsPolicy { SupportsCredentials = true };
        var officePolicy = new CorsPolicy { SupportsCredentials = true };
        new OwnedFeature<CorsPolicy>(shop, app.Services)
            .Configure(shopPolicy, app.Services.GetRequiredService<IHostEnvironment>());
        new OwnedFeature<CorsPolicy>(office, app.Services)
            .Configure(officePolicy, app.Services.GetRequiredService<IHostEnvironment>());

        Assert.Equal(
            (false, true),
            (shopPolicy.SupportsCredentials, officePolicy.SupportsCredentials)
        );
    }

    [Fact]
    public void AddsFeaturesInEveryOrder()
    {
        var results = new List<(bool, int)>();
        foreach (
            var features in
            new AllPermutations<IFeature<CorsPolicy>>(new NoCookies(), new LocationExposingFeature())
        )
        {
            using var app =
                new TestedApp(
                    new FeaturedIngredient<CorsPolicy>(
                        "Second",
                        new FeaturedIngredient<CorsPolicy>(
                            "First",
                            new AllowedOrigins("https://shop.example"),
                            features[0]
                        ),
                        features[1]
                    )
                );
            var policy = app.Services.GetRequiredKeyedService<CorsPolicy>(typeof(AllowedOrigins));
            results.Add((policy.SupportsCredentials, policy.ExposedHeaders.Count));
        }

        Assert.Equal([(false, 1), (false, 1)], results);
    }

    [Fact]
    public void RefusesIngredientWithoutSuchFeature() =>
        Assert.StartsWith(
            "WithoutCookies changes nothing here",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new AllowedOrigins("https://shop.example"),
                    new Url("http://localhost:5001")
                        .WithoutCookies()
                ).Services
            ).Message
        );
}
