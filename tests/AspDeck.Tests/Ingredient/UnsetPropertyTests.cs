using AspDeck.Route;
using AspDeck.Tests.Http;
using AspDeck.Tests.Validation;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class UnsetPropertyTests
{
    [Theory]
    [InlineData("""{"tea":"Green"}""", """{"guest":["The value is missing."],"seat":["The value is missing."]}""")]
    [InlineData("""{"tea":"Green","guest":"Ada"}""", """{"seat":["The value is missing."]}""")]
    [InlineData("""{"tea":"Green","guest":"Ada","seat":{"room":"1"}}""", """{"seat.name":["The value is missing."]}""")]
    [InlineData("""{"tea":"Green","guest":"Ada","seat":{"name":"A"}}""", """{"seat.room":["The value is missing."]}""")]
    [InlineData(
        """{"tea":"Green","guest":"Ada","seat":{"name":"A","room":"1"},"spares":[{"name":"B"}]}""",
        """{"spares[0].room":["The value is missing."]}"""
    )]
    public async Task IsRefusedWithItsPath(string json, string errors)
    {
        var answers =
            new PostedParcelAnswers(
                json,
                new Routes(new CompiledRoute(new SeatOrderCode()))
            );

        Assert.All(
            await Task.WhenAll(
                answers.Answer("/function"),
                answers.Answer("/method")
            ),
            answer => Assert.EndsWith($"\"status\":400,\"errors\":{errors}}}", answer.Body)
        );
    }

    [Fact]
    public async Task CanHaveDefault() =>
        Assert.Equal(
            "ran",
            (
                await new PostedParcelAnswers(
                    """{"tea":"Green","guest":"Ada","seat":{"name":"A","room":"1"}}""",
                    new Routes(new CompiledRoute(new SeatOrderCode()))
                ).Answer("/function")
            ).Body
        );
}
