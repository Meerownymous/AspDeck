using AspDeck.Tests.Rules;
using Xunit;

namespace AspDeck.Tests.Readme;

public sealed class FirstProgramTests
{
    [Theory]
    [InlineData("AspDeck")]
    [InlineData("AspDeck.Azure")]
    [InlineData("AspDeck.Eluvion")]
    [InlineData("AspDeck.OpenApi")]
    [InlineData("AspDeck.OpenId")]
    [InlineData("AspDeck.Testing")]
    public void Compiles(string package) =>
        Assert.Empty(
            new ProgramErrors(new FirstProgram(package))
        );
}
