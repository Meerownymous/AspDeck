using System.Collections;

namespace AspDeck.Clock;

/// <summary>
/// Moments at which the clocks of a time zone show the given date and time, the earliest first.
/// </summary>
// If the clock skips 02:30, it becomes 03:30.
public sealed class ZonedMoments(DateTime localTime, TimeZoneInfo zone) : IEnumerable<DateTimeOffset>
{
    public IEnumerator<DateTimeOffset> GetEnumerator() =>
        Offsets()
            .OrderDescending()
            .Select(offset => new DateTimeOffset(localTime, offset))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private TimeSpan[] Offsets() =>
        zone.IsAmbiguousTime(localTime)
            ? zone.GetAmbiguousTimeOffsets(localTime)
            : [
                zone.GetUtcOffset(localTime)
            ];
}
