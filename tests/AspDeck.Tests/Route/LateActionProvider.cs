using Microsoft.AspNetCore.Mvc.Abstractions;

namespace AspDeck.Tests.Route;

/// <summary>
/// Controller actions that ASP.NET only finds after the token is cancelled.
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
