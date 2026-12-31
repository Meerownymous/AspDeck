using Microsoft.Extensions.Hosting.Internal;
using Tonga.Enumerable;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Moments that a feature sets for a cycle from the given start, in UTC.
/// </summary>
public sealed class UtcRunTimes(
    IFeature<IList<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>> feature,
    string start
) : EnumerableEnvelope<string>(
    new AsEnumerable<string>(() =>
    {
        var runTimes = new List<Func<DateTimeOffset, IEnumerable<DateTimeOffset>>>();
        feature.Configure(runTimes, new HostingEnvironment());
        return
            runTimes[^1](DateTimeOffset.Parse(start))
                .Select(moment => $"{moment.UtcDateTime:yyyy-MM-dd HH:mm:ss}")
                .GetEnumerator();
    })
);
