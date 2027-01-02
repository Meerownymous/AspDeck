using AspDeck.Null;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Null;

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
    public void WritesNoTextOfGoodOutcome()
    {
        var texts = new List<string>();
        new UnrefusedNonNull<IFormattable>(new NotingFormattable(texts), refusal => refusal.Kind)
            .Value();

        Assert.Empty(texts);
    }

    [Fact]
    public void RefusesRefusalWithKindAndContent() =>
        Assert.Equal(
            "The work refused: NoSuch, NoSuch { 7 }",
            Assert.Throws<InvalidOperationException>(() =>
                new UnrefusedNonNull<OneOf<string, NoSuch<int>>>(
                    new NoSuch<int>(7),
                    refusal => $"{refusal.Kind}, {refusal.Content}"
                ).Value()
            ).Message
        );
}
