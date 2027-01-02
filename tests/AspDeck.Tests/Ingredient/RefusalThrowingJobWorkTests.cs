using AspDeck.Ingredient;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RefusalThrowingJobWorkTests
{
    [Fact]
    public async Task ThrowsForRefusalWithoutItsContent() =>
        Assert.Equal(
            "The work refused: NoSuch",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RefusalThrowingJobWork<string, OneOf<Done, NoSuch<string>>>(name => new NoSuch<string>(name))
                        .Value()("ada", CancellationToken.None)
                )
            ).Message
        );

    [Fact]
    public async Task ThrowsForSingleRefusal() =>
        Assert.Equal(
            "The work refused: Conflict",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new RefusalThrowingJobWork<string, Conflict>(_ => new Conflict("Busy"))
                        .Value()("ada", CancellationToken.None)
                )
            ).Message
        );
}
