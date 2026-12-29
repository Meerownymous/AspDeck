using Microsoft.AspNetCore.Mvc.Abstractions;

namespace AspDeck.Tests.Route;

/// <summary>
/// Actions of controllers that ASP.NET finds only once the token is cancelled.
/// </summary>
public sealed class LateActionProvider(CancellationToken arrival) : IActionDescriptorProvider
{
    public int Order => 0;

    public void OnProvidersExecuting(ActionDescriptorProviderContext context)
    { }

    public void OnProvidersExecuted(ActionDescriptorProviderContext context)
    {
        if (arrival.IsCancellationRequested is false)
            context.Results.Clear();
    }
}
