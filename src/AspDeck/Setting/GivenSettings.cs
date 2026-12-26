using Microsoft.Extensions.Configuration;

namespace AspDeck.Setting;

/// <summary>
/// Settings with the given names and values.
/// </summary>
public sealed class GivenSettings(params (string Name, string Value)[] settings) : SettingsEnvelope(
    new ConfigurationSettings(
        () =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(
                    settings.Select(setting => new KeyValuePair<string, string?>(setting.Name, setting.Value))
                ).Build(),
        () => "the given settings"
    )
);
