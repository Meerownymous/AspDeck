using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using AspDeck.Null;

namespace AspDeck.Setting;

/// <summary>
/// Number that throws if it is outside of a range.
/// </summary>
// Both ends belong to the range. The exception shows the source of the number instead of the number itself.
public sealed class RangedNonNull<T>(T number, T min, T max, string source) : INonNull<T> where T : INumber<T>
{
    public T Value() =>
        number >= min && number <= max
            ? number
            : throw new InvalidOperationException(
                min <= max
                    ? FormattableString.Invariant($"The number {OneLine(source)} is outside of {min} to {max}.")
                    : FormattableString.Invariant(
                        $"The range {min} to {max} of {OneLine(source)} has no number. Put the smaller one first."
                    )
            );

    public static implicit operator T(RangedNonNull<T> ranged) => ranged.Value();

    private static string OneLine(string code) => Regex.Replace(code, @"\s*\n\s*", "");
}

/// <summary>
/// Smarts for a number.
/// </summary>
public static partial class NumberSmarts
{
    /// <summary>
    /// Number that throws if it is below the first or above the second given one.
    /// </summary>
    // The compiler fills in the source: the code that the number comes from.
    public static T Ranged<T>(
        this T number,
        T min,
        T max,
        [CallerArgumentExpression(nameof(number))] string source = ""
    ) where T : INumber<T> =>
        new RangedNonNull<T>(number, min, max, source);
}
