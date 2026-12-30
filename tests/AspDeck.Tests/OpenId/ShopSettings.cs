using AspDeck.Setting;

namespace AspDeck.Tests.OpenId;

/// <summary>
/// Settings for the client shop at https://provider.example.
/// </summary>
public sealed class ShopSettings(string secret) : SettingsEnvelope(
    new GivenSettings(
        ("Authority", "https://provider.example"),
        ("ClientId", "shop"),
        ("Secret", secret)
    )
)
{
    /// <summary>
    /// Settings with the secret that the provider knows.
    /// </summary>
    public ShopSettings() : this("green tea")
    { }
}
