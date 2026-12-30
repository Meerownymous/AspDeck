using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AspDeck.LogLine;

/// <summary>
/// Names and values of a log line, with the text that .NET makes from them.
/// </summary>
// If there is no pattern in {OriginalFormat}, the text lists each name with its value.
public sealed class TextFormingLogValues(params KeyValuePair<string, object>[] values)
    : IReadOnlyList<KeyValuePair<string, object>>
{
    private const string PATTERN_NAME = "{OriginalFormat}";
    private const string HOLE_PATTERN = @"\{\{|\}\}|\{(?<name>[^{}:,]+)(?<format>[^{}]*)\}";

    public int Count => values.Length;

    public KeyValuePair<string, object> this[int index] => values[index];

    public IEnumerator<KeyValuePair<string, object>> GetEnumerator() =>
        values
            .AsEnumerable()
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public override string ToString() =>
        values.Any(IsPattern)
            ? FilledPattern($"{values.First(IsPattern).Value}")
            : string.Join(
                ' ',
                values.Select(NamedValue)
            );

    private static bool IsPattern(KeyValuePair<string, object> value) => value.Key == PATTERN_NAME;

    private string NamedValue(KeyValuePair<string, object> value) => $"{value.Key}:{Printed(value.Value, "")}";

    private string FilledPattern(string pattern)
    {
        var usedNames = new List<string>();
        return
            Regex.Replace(
                pattern,
                HOLE_PATTERN,
                hole =>
                {
                    var name = $"{hole.Groups["name"]}";
                    usedNames.Add(name);
                    return
                        name.Length == 0
                            ? hole.Value[..1]
                            : FilledHole(
                                name,
                                usedNames.Count(used => used == name),
                                $"{hole.Groups["format"]}"
                            );
                }
            );
    }

    private string FilledHole(string name, int occurrence, string format) =>
        values
            .Where(value => HaveOneName(value.Key, name))
            .Take(occurrence)
            .Select(value => Printed(value.Value, format))
            .LastOrDefault($"{{{name}}}");

    private static bool HaveOneName(string first, string second) =>
        string.Equals(
            first.TrimStart('@', '$'),
            second.TrimStart('@', '$'),
            StringComparison.OrdinalIgnoreCase
        );

    private string Printed(object value, string format)
    {
        var printed = "[redacted]";
        try
        {
            printed =
                string.Format(
                    CultureInfo.InvariantCulture,
                    $"{{0{format}}}",
                    Sequences()
                        .Where(sequence => ReferenceEquals(sequence, value))
                        .Select(JoinedElements)
                        .FirstOrDefault(
                            NullAsText(value)
                        )
                );
        }
        catch
        { }
        return printed;
    }

    private IEnumerable<IEnumerable> Sequences()
    {
        var contents =
            values
                .Select(value => value.Value)
                .ToArray();
        return
            contents
                .OfType<IEnumerable>()
                .Except(contents.OfType<string>());
    }

    private static object JoinedElements(IEnumerable sequence) =>
        string.Join(
            ", ",
            sequence
                .Cast<object>()
                .Select(NullAsText)
        );

    private static object NullAsText(object value) =>
        new[] { value }
            .OfType<object>()
            .FirstOrDefault("(null)");
}
