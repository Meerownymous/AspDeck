using OneOf;
using Replycate;

namespace AspDeck.Scalar;

/// <summary>
/// Outcome of some work, as long as it is no refusal.
/// </summary>
// It throws for a refusal. Only the declared class of the outcome, or of its case in a OneOf, decides if it is one.
public sealed class UnrefusedOutcome<TOutcome>(
    TOutcome outcome,
    Func<(string Kind, string Content), string> refusalAsText
) : ScalarEnvelope<TOutcome>(() =>
{
    var (declared, content) = DeclaredCase(outcome);
    return
        declared.IsAssignableTo(typeof(IRefusal))
            ? throw new InvalidOperationException(
                $"The work refused: {refusalAsText((declared.Name.Split('`')[0], content()))}"
            )
            : outcome;
})
{
    private static (Type Declared, Func<string> Content) DeclaredCase(TOutcome outcome) =>
        Enumerable
            .Repeat(outcome, 1)
            .OfType<IOneOf>()
            .Select<IOneOf, (Type, Func<string>)>(union => (Cases(typeof(TOutcome))[union.Index], () => $"{union.Value}"))
            .Append((typeof(TOutcome), () => $"{outcome}"))
            .First();

    private static Type[] Cases(Type union) =>
        new[] { union.BaseType }
            .OfType<Type>()
            .Where(parent => union.Assembly != typeof(IOneOf).Assembly)
            .Select(Cases)
            .Append(union.GenericTypeArguments)
            .First();
}
