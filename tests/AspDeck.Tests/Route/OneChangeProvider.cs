using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Tests.Route;

/// <summary>
/// Change provider that reports one change to the controller actions when the token is cancelled.
/// </summary>
public sealed class OneChangeProvider(CancellationToken change) : IActionDescriptorChangeProvider
{
    public IChangeToken GetChangeToken() =>
        change.IsCancellationRequested
            ? NullChangeToken.Singleton
            : new CancellationChangeToken(change);
}
