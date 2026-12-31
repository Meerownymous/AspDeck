using System.Collections.Concurrent;
using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class LazyIngredientTests
{
    [Fact]
    public async Task AddsServicesAndMiddlewareOfMadeIngredient() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new LazyIngredient(() =>
                        new AsIngredient(
                            builder => builder.Services.AddSingleton("Green tea"),
                            Place.BeforeRoute,
                            app =>
                                app.Run(request =>
                                    request.Response.WriteAsync(request.RequestServices.GetRequiredService<string>())
                                )
                        )
                    )
                )
            ).Answer("/")
        );

    [Fact]
    public async Task MakesItsIngredientOnceAtStart()
    {
        var makings = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new LazyIngredient(() =>
                {
                    makings.Enqueue("made");
                    return new Routes(new Get("/tea", () => "Green tea"));
                })
            );
        makings.Enqueue("composed");
        await app.StartAsync();

        Assert.Equal(["composed", "made"], makings);
    }

    [Fact]
    public async Task LogsWrongSettingBeforeStart()
    {
        var notes = new ConcurrentQueue<string>();
        using var app =
            new NotingApp(
                notes,
                new LazyIngredient(() =>
                    new RequestLimit(
                        new GivenSettings(("Limit", "many"))
                            .Value<int>("Limit"),
                        TimeSpan.FromMinutes(1)
                    )
                )
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Contains(
            notes,
            note => note.Contains("The app does not start.")
        );
    }
}
