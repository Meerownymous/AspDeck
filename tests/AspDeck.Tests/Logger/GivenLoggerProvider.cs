using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger provider that uses the same logger for every category.
/// </summary>
public sealed class GivenLoggerProvider(ILogger logger) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => logger;

    public void Dispose()
    { }
}
