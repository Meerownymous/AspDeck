using Xunit;

namespace AspDeck.Tests;

public sealed class ValuesOfClassTests
{
    [Fact]
    public void HasValueOfDerivedClass() =>
        Assert.Equal(
            ["Green tea"],
            new ValuesOfClass<object, string>("Green tea")
        );

    [Fact]
    public void LeavesOutValueOfAnotherClass() =>
        Assert.Empty(new ValuesOfClass<object, string>(7));
}
