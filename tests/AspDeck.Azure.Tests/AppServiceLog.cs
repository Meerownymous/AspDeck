using Tonga.Enumerable;
using Tonga.IO;
using Tonga.Text;

namespace AspDeck.Azure.Tests;

/// <summary>
/// Text of all log files in the local home of Azure App Service.
/// </summary>
public sealed class AppServiceLog() : TextEnvelope(
    new Joined(
        "",
        new DirectoryContent(
            () =>
                Path.Combine(
                    new AppServiceHome()
                        .Str(),
                    "LogFiles"
                ),
            () => true
        ).AsMapped(File.ReadAllText)
    )
);
