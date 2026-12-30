using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Login;

/// <summary>
/// ASP.NET name of the login for the whole app, or nothing.
/// </summary>
public sealed class AppSchemes(IServiceProvider services) : IAsyncEnumerable<string>
{
    public async IAsyncEnumerator<string> GetAsyncEnumerator(CancellationToken cancellationToken = default)
    {
        foreach (var provider in services.GetServices<IAuthenticationSchemeProvider>())
            foreach (
                var scheme in
                new[] { await provider.GetDefaultAuthenticateSchemeAsync() }
                    .OfType<AuthenticationScheme>()
            )
                yield return scheme.Name;
    }
}
