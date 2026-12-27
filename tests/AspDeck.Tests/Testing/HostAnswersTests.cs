using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class HostAnswersTests
{
    [Fact]
    public async Task GivesStatusAndBody() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Accepted, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders", () => Results.Text("Green tea", statusCode: 202))
                    )
                )
            ).Answer("/orders")
        );

    [Fact]
    public async Task AnswersGivenRequest() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7 is gone"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Delete("/orders/{number}", (int number) => $"Order {number} is gone")
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))
        );

    [Fact]
    public async Task AnswersForHostWithoutAspDeck()
    {
        var builder = WebApplication.CreateBuilder([]);
        builder.WebHost.UseTestServer();
        var app = builder.Build();
        app.MapGet("/orders", () => "Green tea");

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(app)
                .Answer("/orders")
        );
    }

    [Fact]
    public async Task StopsHost()
    {
        var stopped = false;
        await new HostAnswers(
            new TestedApp(
                new AsIngredient(
                    Place.Routes,
                    app => app.Lifetime.ApplicationStopped.Register(() => stopped = true)
                )
            )
        ).Answer("/orders");

        Assert.True(stopped);
    }

    [Fact]
    public async Task DisposesHost()
    {
        var app = new TestedApp(new Routes());
        await new HostAnswers(app)
            .Answer("/orders");

        Assert.Throws<ObjectDisposedException>(() => app.Services.GetRequiredService<IServiceProvider>());
    }
}
