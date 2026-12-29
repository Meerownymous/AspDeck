using System.Text.Encodings.Web;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that lets nobody in and says nothing about how to try.
/// </summary>
public sealed class ShopTokenLogin() : LoginEnvelope(
    () =>
        new AsRoute(builder =>
            builder.Services
                .Configure<AuthenticationOptions>(options =>
                    options.AddScheme("Shop/token", scheme => scheme.HandlerType = typeof(ShopTokenAuthentication))
                ).AddAuthentication()
        ),
    () => ["Shop/token"],
    _ => false
)
{
    private sealed class ShopTokenAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());
    }
}
