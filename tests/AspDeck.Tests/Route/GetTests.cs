using System.Net;
using System.Net.Http.Json;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class GetTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        var orderId = Guid.NewGuid();
        using var app =
            new TestedApp(
                new Routes(
                    new Get(
                        "/orders/{id}",
                        (Guid id) => new Order(id)
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            new Order(orderId),
            await client.GetFromJsonAsync<Order>($"/orders/{orderId}")
        );
    }

    [Fact]
    public async Task AwaitsAnswer()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get(
                            "/orders/{number}",
                            async (int number) =>
                            {
                                await Task.Yield();
                                return $"Order {number}";
                            }
                        )
                    )
                )
            ).Answer("/orders/7")
        );
    }

    [Theory]
    [InlineData("/orders/11111111-1111-1111-1111-111111111111", HttpStatusCode.OK, "{\"id\":\"11111111-1111-1111-1111-111111111111\"}")]
    [InlineData("/orders/77777777-7777-7777-7777-777777777777", HttpStatusCode.NotFound, "")]
    public async Task AnswersWithNamedStatus(string path, HttpStatusCode status, string body)
    {
        var orders = new[] { new Order(new Guid("11111111-1111-1111-1111-111111111111")) };

        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{id}",
                            Results<Ok<Order>, NotFound> (Guid id) =>
                                orders.Any(order => order.Id == id)
                                    ? TypedResults.Ok(
                                        orders.First(order => order.Id == id)
                                    )
                                    : TypedResults.NotFound()
                        )
                    )
                )
            ).Answer(path)
        );
    }

    [Theory]
    [InlineData("/orders/11111111-1111-1111-1111-111111111111", HttpStatusCode.OK, "{\"id\":\"11111111-1111-1111-1111-111111111111\"}")]
    [InlineData("/orders/77777777-7777-7777-7777-777777777777", HttpStatusCode.NotFound, "")]
    public async Task AwaitsNamedStatus(string path, HttpStatusCode status, string body)
    {
        Func<Guid, Task<Order[]>> idAsOrders =
            id => Task.FromResult<Order[]>(id == new Guid("11111111-1111-1111-1111-111111111111") ? [new Order(id)] : []);

        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{id}",
                            async Task<Results<Ok<Order>, NotFound>> (Guid id) =>
                                await idAsOrders(id) is [var order]
                                    ? TypedResults.Ok(order)
                                    : TypedResults.NotFound()
                        )
                    )
                )
            ).Answer(path)
        );
    }

    [Fact]
    public async Task RefusesOtherMethods()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.MethodNotAllowed, ""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/hello", () => "Hello!"))
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/hello"))
        );
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "GET /orders",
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
                        new Get("/orders/{number}",
                            new AsHttpAnswer((int number) => $"Order {number}")
                        )
                    )
                )
            ).Answer("/orders/7")
        );

    [Fact]
    public async Task ReadsListAtEachRequest()
    {
        var teas = new List<string> { "Green tea" };
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/teas",
                        teas.ToAsyncEnumerable()
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        var before = await client.GetStringAsync("/teas");
        teas.Add("Earl Grey");

        Assert.Equal(
            ("[\"Green tea\"]", "[\"Green tea\",\"Earl Grey\"]"),
            (before, await client.GetStringAsync("/teas"))
        );
    }

    [Fact]
    public async Task WritesFieldsOfDerivedDrink() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "[{\"$type\":\"coffee\",\"shots\":2,\"name\":\"Espresso\"}]"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/drinks",
                            new Drink[] { new Coffee("Espresso", 2) }
                                .ToAsyncEnumerable()
                        )
                    )
                )
            ).Answer("/drinks")
        );

    [Fact]
    public async Task StopsListOfLeavingCaller()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var cancelled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var leaving = new CancellationTokenSource();
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/orders", new SlowOrders(started, cancelled))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        var request = client.GetStringAsync("/orders", leaving.Token);
        await started.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => request);

        Assert.Null(
            await Record.ExceptionAsync(() =>
                cancelled.Task.WaitAsync(
                    TimeSpan.FromSeconds(10)
                )
            )
        );
    }
}
