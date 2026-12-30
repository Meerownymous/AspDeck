using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AspDeck.LoginKey;

/// <summary>
/// ASP.NET data protection that uses the given login keys.
/// </summary>
// Two of them with the same keys and application name can read each other's texts, on any server.
public sealed class LoginDataProtectionProvider(IXmlRepository keys, string applicationName, ILoggerFactory log) : IDataProtectionProvider
{
    private readonly Lazy<IDataProtectionProvider> protection = new(() => Protection(keys, applicationName, log));

    public IDataProtector CreateProtector(string purpose) => protection.Value.CreateProtector(purpose);

    private static IDataProtectionProvider Protection(IXmlRepository keys, string applicationName, ILoggerFactory log)
    {
        var services = new ServiceCollection();
        services
            .AddSingleton(log)
            .AddDataProtection()
            .SetApplicationName(applicationName)
            .AddKeyManagementOptions(options => options.XmlRepository = keys);
        return
            services
                .BuildServiceProvider()
                .GetRequiredService<IDataProtectionProvider>();
    }
}
