using Microsoft.Extensions.Logging;

namespace AspDeck.LogLine;

/// <summary>
/// Logger factory that keeps request values out of the log lines of AspDeck and ASP.NET.
/// </summary>
// In all other lines, the given functions replace values.
public sealed class RedactingLoggers(
    ILoggerFactory inner,
    Func<object[], ILookup<object, object>>[] replacements
) : ILoggerFactory
{
    private readonly string[] aspDeckNames =
    [
        "AuthenticationScheme", "Caller", "Cycle", "FailureMessage", "Jobs", "Kinds", "Method", "Path", "Paths", "Pause",
        "Route", "Seconds", "Try", "Warning", "Work"
    ];

    private readonly string[] aspNetNames =
    [
        "ActionId", "ActionName", "AuthenticationScheme", "CandidateCount", "ConnectionId", "ContentLength",
        "Count", "CreationDate", "Duration", "ElapsedMilliseconds", "Endpoint", "EndpointName", "Endpoints", "ErrorCode",
        "ExpirationDate", "FilterType", "HttpMethod", "HubName", "KeyId", "Method", "ParameterName", "ParameterType",
        "PolicyName", "Protocol", "RequestId", "RoutePattern", "RouteTemplate", "Scheme", "Schemes", "Size", "StatusCode",
        "StreamId", "Template", "TraceIdentifier", "TransportConnectionId", "TransportType", "Type", "count", "statusCode"
    ];

    private readonly string[] addressNames =
    [
        "Path", "PathBase", "Query", "QueryString", "RequestPath", "URI", "Uri", "VirtualPath"
    ];

    public ILogger CreateLogger(string categoryName)
    {
        var logger = inner.CreateLogger(categoryName);
        return
            categoryName switch
            {
                _ when IsWithin("AspDeck", categoryName) => new NameCheckingLogger(logger, aspDeckNames, []),
                _ when IsWithin("Microsoft.AspNetCore", categoryName) || IsWithin("System.Net.Http", categoryName) =>
                    new NameCheckingLogger(logger, aspNetNames, addressNames),
                _ when replacements.Length > 0 => new ValueReplacingLogger(logger, replacements),
                _ => logger
            };
    }

    public void AddProvider(ILoggerProvider provider) => inner.AddProvider(provider);

    public void Dispose()
    { }

    private static bool IsWithin(string name, string categoryName) =>
        $"{categoryName}.".StartsWith($"{name}.", StringComparison.Ordinal);
}
