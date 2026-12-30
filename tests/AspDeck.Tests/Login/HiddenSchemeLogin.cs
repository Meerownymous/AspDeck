using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login that uses a service to set its default scheme.
/// </summary>
public sealed class HiddenSchemeLogin() : LoginEnvelope(
    () =>
        new AsRoute(builder =>
            builder.Services
                .AddOptions<AuthenticationOptions>()
                .Configure<IConfiguration>((options, _) => options.DefaultScheme = "Hidden")
        ),
    () => ["Hidden"],
    _ => true
);
