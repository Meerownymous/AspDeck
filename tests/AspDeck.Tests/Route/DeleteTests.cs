using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class DeleteTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7 is gone"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Delete(
                            "/orders/{number}",
                            (int number) => $"Order {number} is gone"
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))
        );
    }

    [Fact]
    public async Task AnswersWithoutContent()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.NoContent, ""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Delete("/orders/{number}", (int number) => TypedResults.NoContent()))
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))
        );
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Delete("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "DELETE /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task TakesAnswer() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Delete("/orders/{number}",
                            new AsHttpAnswer((int number) => $"Order {number}")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))
        );
}
