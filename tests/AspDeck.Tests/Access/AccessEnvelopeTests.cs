using System.Collections.Concurrent;
using System.Security.Claims;
using Xunit;

namespace AspDeck.Tests.Access;

public sealed class AccessEnvelopeTests
{
    [Fact]
    public async Task HandsTokenThroughDecorator()
    {
        using var cancellation = new CancellationTokenSource();
        var tokens = new ConcurrentQueue<CancellationToken>();
        await new GivenAccess(
            new TokenNotingAccess(tokens)
        ).Allows(new ClaimsPrincipal(), cancellation.Token);

        Assert.Equal([cancellation.Token], tokens);
    }

    [Fact]
    public async Task NeedsNoToken()
    {
        var tokens = new ConcurrentQueue<CancellationToken>();
        await new TokenNotingAccess(tokens)
            .Allows(new ClaimsPrincipal());

        Assert.Equal([CancellationToken.None], tokens);
    }
}
