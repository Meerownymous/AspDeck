using System.Collections;
using System.Globalization;

namespace AspDeck.Cron;

/// <summary>
/// Numbers that one field of a cron pattern lists.
/// </summary>
// It throws if the text is not a valid field.
public sealed class CronFieldNumbers(
    string title,
    string text,
    (int Lowest, int Highest) limits,
    params string[] names
) : IEnumerable<int>
{
    public IEnumerator<int> GetEnumerator() =>
        text.Split(',')
            .SelectMany(Numbers)
            .Distinct()
            .Order()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private IEnumerable<int> Numbers(string part)
    {
        var (first, last) = RangeOrThrow(part);
        var step = StepOrThrow(part);
        return
            Enumerable.Range(first, last - first + 1)
                .Where(number => (number - first) % step == 0);
    }

    private (int First, int Last) RangeOrThrow(string part)
    {
        var ends =
            part.Split('/')[0]
                .Split('-') switch
            {
                ["*"] => limits,
                [var number] =>
                    (
                        NumberOrThrow(number, name => Array.IndexOf(names, name)),
                        NumberOrThrow(number, name => Array.IndexOf(names, name))
                    ),
                [var first, var last] =>
                    (
                        NumberOrThrow(first, name => Array.IndexOf(names, name)),
                        NumberOrThrow(last, name => Array.LastIndexOf(names, name))
                    ),
                _ => throw Refusal()
            };
        return ends.Item1 <= ends.Item2 ? ends : throw Refusal();
    }

    private int NumberOrThrow(string number, Func<string, int> nameAsIndex)
    {
        var index = nameAsIndex(number.ToUpperInvariant());
        return
            index >= 0
                ? limits.Lowest + index
                : WholeNumberOrThrow(number, limits);
    }

    private int StepOrThrow(string part) =>
        part.Split('/') switch
        {
            [_] => 1,
            [var range, var step] when range == "*" || range.Contains('-') =>
                WholeNumberOrThrow(step, (1, limits.Highest)),
            _ => throw Refusal()
        };

    private int WholeNumberOrThrow(string number, (int Lowest, int Highest) range) =>
        int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var whole)
        && whole >= range.Lowest
        && whole <= range.Highest
            ? whole
            : throw Refusal();

    private InvalidOperationException Refusal() =>
        new InvalidOperationException(
            $"The {title} '{text}' is not valid in a cron pattern. "
            + $"It needs numbers from {limits.Lowest} to {limits.Highest}, such as {limits.Lowest}, "
            + $"{limits.Lowest}-{limits.Highest}, {limits.Lowest},{limits.Highest} or */2."
        );
}
