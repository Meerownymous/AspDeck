using System.Collections;

namespace AspDeck.Clock;

/// <summary>
/// Moments at which the clocks of a time zone show the given date and time, the earliest first.
/// </summary>
// There are two if the clock goes back over that time. If the clock skips it, the moment moves by the same amount: 02:30
// becomes 03:30.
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
