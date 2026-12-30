using System.Text;
using AspDeck.Setting;
using Microsoft.Extensions.Configuration;

namespace AspDeck.Tests.Setting;

/// <summary>
/// Settings from the given JSON.
/// </summary>
public sealed class JsonSettings(string json) : SettingsEnvelope(
    new ConfigurationSettings(
        () =>
            new ConfigurationBuilder()
                .AddJsonStream(
                    new MemoryStream(
                        Encoding.UTF8.GetBytes(json)
                    )
                ).Build(),
        () => "the JSON"
    )
);
