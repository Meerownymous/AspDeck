using AspDeck.Scalar;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Scalar;

public sealed class UnrefusedOutcomeTests
{
    [Fact]
    public void GivesGoodOutcome() =>
        Assert.Equal<OneOf<string, NoSuch>>(
            "tea",
            new UnrefusedOutcome<OneOf<string, NoSuch>>("tea", refusal => refusal.Kind)
                .Value()
        );

    [Fact]
    public void WritesNoTextOfGoodOutcome()
    {
        var texts = new List<string>();
        new UnrefusedOutcome<IFormattable>(new NotingFormattable(texts), refusal => refusal.Kind)
            .Value();

        Assert.Empty(texts);
    }

    [Fact]
    public void RefusesRefusalWithKindAndContent() =>
        Assert.Equal(
            "The work refused: NoSuch, NoSuch { 7 }",
            Assert.Throws<InvalidOperationException>(() =>
                new UnrefusedOutcome<OneOf<string, NoSuch<int>>>(
                    new NoSuch<int>(7),
                    refusal => $"{refusal.Kind}, {refusal.Content}"
                ).Value()
            ).Message
        );
}
