using AspDeck.Rules;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class UnfillableRecordAnalyzerTests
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
            [$"{method} reads no body, so nothing fills 'order'. Take values of the path, or use Post, Put or Patch."],
            new ReportedMessages(
                new UnfillableRecordAnalyzer(),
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
                new UnfillableRecordAnalyzer(),
                new RouteCode(route)
            )
        );
    }
}
