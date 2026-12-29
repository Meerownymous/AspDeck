using System.Xml.Linq;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.Key;

/// <summary>
/// Data protection of ASP.NET with the given keys.
/// </summary>
// Two with the same keys and application name read each other's texts, on any server.
public sealed class KeysDataProtectionProvider(IKeys keys, string applicationName, ILoggerFactory log) : IDataProtectionProvider
{
    private readonly Lazy<IDataProtectionProvider> protection = new(() => Protection(keys, applicationName, log));

    public IDataProtector CreateProtector(string purpose) => protection.Value.CreateProtector(purpose);

    private static IDataProtectionProvider Protection(IKeys keys, string applicationName, ILoggerFactory log)
    {
        var services = new ServiceCollection();
        services
            .AddSingleton(log)
            .AddDataProtection()
            .SetApplicationName(applicationName)
            .AddKeyManagementOptions(options => options.XmlRepository = new KeysXmlRepository(keys));
        return
            services
                .BuildServiceProvider()
                .GetRequiredService<IDataProtectionProvider>();
    }

    private sealed class KeysXmlRepository(IKeys keys) : IXmlRepository
    {
        public IReadOnlyCollection<XElement> GetAllElements() =>
            Task.Run(keys.All)
                .GetAwaiter()
                .GetResult()
                .Select(key => XElement.Parse(key))
                .ToArray();

        public void StoreElement(XElement element, string friendlyName) =>
            Task.Run(() => keys.Add(friendlyName, $"{element}"))
                .GetAwaiter()
                .GetResult();
    }
}
