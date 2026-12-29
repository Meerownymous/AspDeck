using System.Collections.Concurrent;
using AspDeck.Role;
using Xunit;

namespace AspDeck.Tests.Role;

public sealed class AsRoleSourceTests
{
    [Fact]
    public async Task TakesEachFormOfFunction()
    {
        var roles = new List<string>();
        foreach (
            var source in
            new[]
            {
                new AsRoleSource(user => [user.Name]),
                new AsRoleSource(user => Task.FromResult<string[]>([user.Name])),
                new AsRoleSource(async user => await Task.FromResult<string[]>([user.Name])),
                new AsRoleSource((user, _) => Task.FromResult<string[]>([user.Name])),
                new AsRoleSource(async (user, cancel) =>
                {
                    await Task.Delay(0, cancel);
                    return [user.Name];
                }),
                new AsRoleSource(new AsRoleSource(user => [user.Name]).Roles)
            }
        )
            roles.AddRange(
                await source.Roles(new User(Guid.NewGuid(), "ada", ""))
            );

        Assert.Equal(["ada", "ada", "ada", "ada", "ada", "ada"], roles);
    }

    [Fact]
    public async Task GetsTokenThroughDecorator()
    {
        using var cancellation = new CancellationTokenSource();
        var tokens = new ConcurrentQueue<CancellationToken>();
        await new GivenRoleSource(
            new TokenNotingRoleSource(tokens)
        ).Roles(new User(Guid.NewGuid(), "ada", ""), cancellation.Token);

        Assert.Equal([cancellation.Token], tokens);
    }
}
