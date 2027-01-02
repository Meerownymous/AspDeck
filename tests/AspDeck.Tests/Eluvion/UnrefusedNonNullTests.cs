using AspDeck.Eluvion;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class UnrefusedNonNullTests
{
    [Fact]
    public void GivesGoodOutcome() =>
        Assert.Equal<OneOf<string, NoSuch>>(
            "tea",
            new UnrefusedNonNull<OneOf<string, NoSuch>>("tea", refusal => refusal.Kind)
                .Value()
        );

    [Fact]
    public void RefusesRefusalWithKindAndContent() =>
        Assert.Equal(
            "The use case refused: NoSuch, NoSuch { 7 }",
            Assert.Throws<InvalidOperationException>(() =>
                new UnrefusedNonNull<OneOf<string, NoSuch<int>>>(
                    new NoSuch<int>(7),
                    refusal => $"{refusal.Kind}, {refusal.Content}"
                ).Value()
            ).Message
        );
}
