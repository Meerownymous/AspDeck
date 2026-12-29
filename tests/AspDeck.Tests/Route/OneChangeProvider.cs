using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Tests.Route;

/// <summary>
/// One change to the actions of controllers, as the token is cancelled.
/// </summary>
public sealed class OneChangeProvider(CancellationToken change) : IActionDescriptorChangeProvider
{
    public IChangeToken GetChangeToken() =>
        change.IsCancellationRequested
            ? NullChangeToken.Singleton
            : new CancellationChangeToken(change);
}
