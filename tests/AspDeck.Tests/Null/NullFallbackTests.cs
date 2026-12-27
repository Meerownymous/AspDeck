using AspDeck.Null;
using Xunit;

namespace AspDeck.Tests.Null;

public sealed class NullFallbackTests
{
    [Fact]
    public void Value_MakesTheResult_OfAGivenValue() =>
        Assert.Equal(
            5,
            new NullFallback<string, int>("hello", given => given.Length, () => -1)
                .Value()
        );

    [Fact]
    public void Value_IsTheFallback_ForNull() =>
        Assert.Equal(
            -1,
            new NullFallback<string, int>(
                Environment.GetEnvironmentVariable($"MISSING_{Guid.NewGuid():N}"),
                given => given.Length,
                () => -1
            ).Value()
        );

    [Fact]
    public void Value_IsTheGivenValue() =>
        Assert.Equal(
            "hello",
            new NullFallback<string>("hello", () => "nothing")
                .Value()
        );

    [Fact]
    public void Value_IsTheFallback_WhereNoValueCame() =>
        Assert.Equal(
            "nothing",
            new NullFallback<string>(
                Environment.GetEnvironmentVariable($"MISSING_{Guid.NewGuid():N}"),
                () => "nothing"
            ).Value()
        );
}
