using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace Shop.Tests;

public sealed class TeaShopTests
{
    [Fact]
    public async Task ShowsPageToEveryone() =>
        Assert.Contains(
            "<h1>Tea shop</h1>",
            (
                await new HostAnswers(new ShopApp())
                    .Answer("/")
            ).Body
        );

    [Fact]
    public async Task ListsProductsToEveryone() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """[{"id":1,"name":"Green tea","price":4.50,"stock":5}]"""),
            await new HostAnswers(new ShopApp())
                .Answer("/products")
        );

    [Theory]
    [InlineData("/orders")]
    [InlineData("/orders/00000000-0000-0000-0000-000000000000")]
    [InlineData("/settings/shelf")]
    public async Task ClosesRouteToStranger(string path) =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(new ShopApp())
                    .Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("ada")]
    [InlineData("admin")]
    public async Task TakesOrderFromEachClient(string clientId) =>
        Assert.Equal(
            HttpStatusCode.Created,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    new HostAnswers(new ShopApp())
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Content = new StringContent("""{"productId":1,"count":2}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Fact]
    public async Task SendsAddressOfOrder()
    {
        using var app = new ShopApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Basic",
                Convert.ToBase64String("ada:example-only"u8)
            );
        using var response =
            await client.PostAsync(
                "/orders",
                new StringContent("""{"productId":1,"count":2}""", null, "application/json")
            );
        var order = await response.Content.ReadAsStringAsync();

        Assert.Equal(
            order,
            await client.GetStringAsync(response.Headers.Location)
        );
    }

    [Theory]
    [InlineData("""{"productId":7,"count":1}""", HttpStatusCode.NotFound, "")]
    [InlineData("""{"productId":1,"count":6}""", HttpStatusCode.UnprocessableEntity, """{"count":6,"stock":5}""")]
    [InlineData("""{"productId":1,"count":0}""", HttpStatusCode.UnprocessableEntity, """{"count":0,"stock":5}""")]
    public async Task RefusesOrder(string wish, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new CredentialsSendingAnswers(
                "ada",
                new HostAnswers(new ShopApp())
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/orders")
                {
                    Content = new StringContent(wish, null, "application/json")
                }
            )
        );

    [Theory]
    [InlineData("ada", true)]
    [InlineData("admin", false)]
    public async Task ListsOrdersToOwnerAlone(string clientId, bool listed)
    {
        using var app = new ShopApp();
        await app.StartAsync();
        var order =
            await new CredentialsSendingAnswers("ada", new RunningAnswers(app))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Content = new StringContent("""{"productId":1,"count":2}""", null, "application/json")
                    }
                );

        Assert.Equal(
            new Answer(HttpStatusCode.OK, listed ? $"[{order.Body}]" : "[]"),
            await new CredentialsSendingAnswers(clientId, new RunningAnswers(app))
                .Answer("/orders")
        );
    }

    [Theory]
    [InlineData("ada", HttpStatusCode.OK)]
    [InlineData("admin", HttpStatusCode.NotFound)]
    public async Task ShowsOrderToOwnerAlone(string clientId, HttpStatusCode status)
    {
        using var app = new ShopApp();
        await app.StartAsync();
        var order =
            await new CredentialsSendingAnswers("ada", new RunningAnswers(app))
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Content = new StringContent("""{"productId":1,"count":2}""", null, "application/json")
                    }
                );

        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(clientId, new RunningAnswers(app))
                    .Answer($"/orders/{JsonElement.Parse(order.Body).GetProperty("id")}")
            ).Status
        );
    }

    [Fact]
    public async Task RefusesOrderOfOtherWebsite() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new CredentialsSendingAnswers(
                    "ada",
                    new HostAnswers(new ShopApp())
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Headers = { { "Sec-Fetch-Site", "cross-site" } },
                        Content = new StringContent("""{"productId":1,"count":2}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("ada", HttpStatusCode.Forbidden, "")]
    [InlineData("admin", HttpStatusCode.OK, """{"pieces":5}""")]
    public async Task ShowsSettingsToAdminAlone(string clientId, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new CredentialsSendingAnswers(
                clientId,
                new HostAnswers(new ShopApp())
            ).Answer("/settings/shelf")
        );

    [Theory]
    [InlineData("ada", 20, HttpStatusCode.Forbidden, 5)]
    [InlineData("admin", 20, HttpStatusCode.OK, 20)]
    [InlineData("admin", -1, HttpStatusCode.UnprocessableEntity, 5)]
    public async Task ChangesSettingsForAdminAlone(string clientId, int pieces, HttpStatusCode status, int size)
    {
        var shelf = new RamShelf(new ShelfSize(5));
        var answer =
            await new CredentialsSendingAnswers(
                clientId,
                new HostAnswers(new ShopApp(shelf))
            ).Answer(
                new HttpRequestMessage(HttpMethod.Put, "/settings/shelf")
                {
                    Content = new StringContent($$"""{"pieces":{{pieces}}}""", null, "application/json")
                }
            );

        Assert.Equal(
            (status, new ShelfSize(size)),
            (answer.Status, shelf.Size())
        );
    }

    [Fact]
    public async Task KeepsOrdersOutOfBrowserStorage()
    {
        using var app = new ShopApp();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "no-store"),
            await new CredentialsSendingAnswers("ada", new CacheTellingAnswers(app))
                .Answer("/orders")
        );
    }

    [Fact]
    public async Task CompressesPage()
    {
        using var app = new ShopApp();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");
        using var response = await client.GetAsync("/");

        Assert.Equal(["br"], response.Content.Headers.ContentEncoding);
    }

    [Theory]
    [InlineData("\"/products\"")]
    [InlineData("\"/orders/{id}\"")]
    [InlineData("\"/settings/shelf\"")]
    public async Task DescribesRoute(string path) =>
        Assert.Contains(
            path,
            (
                await new HostAnswers(new ShopApp())
                    .Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task TellsItsHealth() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(new ShopApp())
                    .Answer("/health")
            ).Status
        );

    [Theory]
    [InlineData(99, HttpStatusCode.OK)]
    [InlineData(100, HttpStatusCode.TooManyRequests)]
    public async Task LimitsRequests(int earlierRequests, HttpStatusCode status)
    {
        using var app = new ShopApp();
        await app.StartAsync();
        foreach (var _ in Enumerable.Range(0, earlierRequests))
            await new RunningAnswers(app)
                .Answer("/products");

        Assert.Equal(
            status,
            (
                await new RunningAnswers(app)
                    .Answer("/products")
            ).Status
        );
    }

    [Fact]
    public async Task HidesFailure() =>
        Assert.Equal(
            new Answer(HttpStatusCode.InternalServerError, "Sorry, please try again."),
            await new CredentialsSendingAnswers(
                "ada",
                new HostAnswers(
                    new ShopApp(
                        new RamShelf(new ShelfSize(5)),
                        new FailingOrders("The storage at 10.0.0.4 is down.")
                    )
                )
            ).Answer("/orders")
        );
}
