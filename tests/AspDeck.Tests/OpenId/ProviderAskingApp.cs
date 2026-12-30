using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Testing;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Web app in memory whose logins use the given provider, which is also in memory.
/// </summary>
public sealed class ProviderAskingApp(IHost provider, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            new JoinedIngredient(ingredients),
            new AsIngredient(builder =>
                builder.Services.ConfigureAll<OpenIdConnectOptions>(options =>
                    options.BackchannelHttpHandler =
                        provider
                            .GetTestServer()
                            .CreateHandler()
                )
            )
        )
);
