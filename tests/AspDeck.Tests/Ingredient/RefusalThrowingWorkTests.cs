using AspDeck.Ingredient;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RefusalThrowingWorkTests
{
    [Theory]
    [InlineData(1, "The work refused: Unavailable { The database does not answer. }")]
    [InlineData(2, "The work refused: NoSuch { 7 }")]
    public async Task ThrowsForRefusal(int position, string expected)
    {
        OneOf<Done, Unavailable, NoSuch<int>>[] outcomes =
            [new Done(), new Unavailable("The database does not answer."), new NoSuch<int>(7)];

        Assert.Equal(
            expected,
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RefusalThrowingWork<OneOf<Done, Unavailable, NoSuch<int>>>(() => outcomes[position])
                        .Value()(CancellationToken.None)
                )
            ).Message
        );
    }

    [Fact]
    public async Task ThrowsForSingleRefusal() =>
        Assert.Equal(
            "The work refused: Conflict { Busy }",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RefusalThrowingWork<Conflict>(() => new Conflict("Busy"))
                        .Value()(CancellationToken.None)
                )
            ).Message
        );
}
