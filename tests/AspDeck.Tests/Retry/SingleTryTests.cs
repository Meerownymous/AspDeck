using AspDeck.Retry;
using Xunit;

namespace AspDeck.Tests.Retry;

public sealed class SingleTryTests
{
    [Fact]
    public void HasNoPause() => Assert.Empty(new SingleTry());
}
