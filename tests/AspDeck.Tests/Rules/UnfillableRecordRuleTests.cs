using AspDeck.Rules;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class UnfillableRecordRuleTests
{
    [Theory]
    [InlineData("new Get(\"/orders\", (NewOrder order) => order.Item)", "GET")]
    [InlineData("new Delete(\"/orders\", (NewOrder order) => order.Item)", "DELETE")]
    [InlineData("new Get(\"/orders/{id}\", async (int id, NewOrder order) => order.Item)", "GET")]
    [InlineData("new Get(\"/orders\", Orders.Item)", "GET")]
    [InlineData("new Get(\"/orders\", (Quantity? order) => \"Tea\")", "GET")]
    public void WarnsOfRecord(string route, string method)
    {
        Assert.Equal(
            [
                $"{method} reads no body, so nothing fills 'order'. "
                + "Take values of the path or the query, or use Post, Put or Patch."
            ],
            new ReportedMessages(
                new UnfillableRecordRule(),
                new RouteCode(route)
            )
        );
    }

    [Theory]
    [InlineData("new Get(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200())", "GET")]
    [InlineData("new Delete(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200())", "DELETE")]
    [InlineData("new Get(\"/orders/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewOrder>()).Responding(Orders.Change, new Ok200())", "GET")]
    [InlineData("new Get(\"/{a}/{b}\").Taking(new RouteValue<int>(\"a\"), new JsonBody<NewOrder>(), new RouteValue<int>(\"b\"), new LoggedInUser(), new RouteValue<int>(\"a\")).Responding((a, order, b, user, c) => order.Item, new Ok200())", "GET")]
    [InlineData("new Get(\"/orders\", ordering.Taking(new JsonBody<NewOrder>()).Responding(new Ok200(), new NotFound404()))", "GET")]
    [InlineData("new Get(\"/orders\", ordering.Taking(new JsonBody<NewOrder>()))", "GET")]
    [InlineData("new Delete(\"/orders/{id}\", ordering.Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewOrder>(), (id, order) => order).Responding(new Ok200(), new NotFound404()))", "DELETE")]
    [InlineData("new RouteGroup(\"/shop\", new Get(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200()))", "GET")]
    public void WarnsOfJsonBody(string route, string method)
    {
        Assert.Equal(
            [
                $"{method} reads no body, so nothing fills 'JsonBody<NewOrder>'. "
                + "Take values of the path or the query, or use Post, Put or Patch."
            ],
            new ReportedMessages(
                new UnfillableRecordRule(),
                new RouteCode(route)
            )
        );
    }

    [Theory]
    [InlineData("new Get(\"/notes\").Taking(new Base64Body()).Responding(note => note, new Ok200())", "GET")]
    [InlineData("new Get(\"/notes\").Taking(new JsonText<NewOrder>(new Base64Body())).Responding(Orders.Item, new Ok200())", "GET")]
    [InlineData("new Delete(\"/notes\").Taking(new Base64Body()).Responding(note => note, new Ok200())", "DELETE")]
    public void WarnsOfBase64Body(string route, string method) =>
        Assert.Equal(
            [
                $"{method} reads no body, so nothing fills 'Base64Body'. "
                + "Take values of the path or the query, or use Post, Put or Patch."
            ],
            new ReportedMessages(
                new UnfillableRecordRule(),
                new RouteCode(route)
            )
        );

    [Fact]
    public void WarnsAtJsonBody() =>
        Assert.Equal(
            ["new JsonBody<NewOrder>()"],
            new ReportedDiagnostics(
                new UnfillableRecordRule(),
                new RouteCode(
                    "new Get(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200())"
                )
            ).Select(diagnostic =>
                $"{diagnostic.Location.SourceTree}"
                    .Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
            )
        );

    [Theory]
    [InlineData("new Post(\"/notes\").Taking(new Base64Body()).Responding(note => note, new Ok200())")]
    [InlineData("new Post(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200())")]
    [InlineData("new Put(\"/orders/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewOrder>()).Responding(Orders.Change, new Ok200())")]
    [InlineData("new Patch(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200())")]
    [InlineData("new Post(\"/orders\", ordering.Taking(new JsonBody<NewOrder>()).Responding(new Ok200(), new NotFound404()))")]
    [InlineData("new HttpMethodRoute(\"QUERY\", \"/orders\", ordering.Taking(new JsonBody<NewOrder>()).Responding(new Ok200(), new NotFound404()))")]
    [InlineData("new JoinedRoute(new Get(\"/orders\", () => 1), new Post(\"/orders\").Taking(new JsonBody<NewOrder>()).Responding(Orders.Item, new Ok200()))")]
    [InlineData("new Get(\"/orders/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(id => id, new Ok200())")]
    [InlineData("new Get(\"/orders\", new AsHttpAnswer((NewOrder order) => order.Item))")]
    public void LetsOtherAnswerPass(string route)
    {
        Assert.Empty(
            new ReportedMessages(
                new UnfillableRecordRule(),
                new RouteCode(route)
            )
        );
    }

    [Theory]
    [InlineData("new Post(\"/orders\", (NewOrder order) => order.Item)")]
    [InlineData("new Put(\"/orders\", (NewOrder order) => order.Item)")]
    [InlineData("new Patch(\"/orders\", (NewOrder order) => order.Item)")]
    [InlineData("new Get(\"/orders/{id}\", (Guid id) => id)")]
    [InlineData("new Get(\"/orders\", (HttpResponse response) => \"Tea\")")]
    [InlineData("new Get(\"/orders\", ([AsParameters] NewOrder order) => order.Item)")]
    [InlineData("new Delete(\"/orders\", ([FromBody] NewOrder order) => order.Item)")]
    [InlineData("new Get(\"/orders/{number}\", (OrderNumber number) => number.Digits)")]
    [InlineData("new Get(\"/orders\", (Page page) => page.Number)")]
    [InlineData("new Get(\"/orders\", (User user) => user.Name)")]
    public void LetsFillableParameterPass(string route)
    {
        Assert.Empty(
            new ReportedMessages(
                new UnfillableRecordRule(),
                new RouteCode(route)
            )
        );
    }
}
