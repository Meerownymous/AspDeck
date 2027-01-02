using AspDeck.Rules;
using AspDeck.Snippers;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class RuleIdTests
{
    [Fact]
    public void EndsWithNameOfRule() =>
        Assert.Equal(
            [
                $"DECK1001_{nameof(UnfillableRecordRule)}",
                $"DECK1002_{nameof(DroppedTaskRule)}",
                $"DECK1003_{nameof(UnansweredRefusalRule)}",
                $"DECK2001_{nameof(RoutePathLineRule)}",
                $"DECK2002_{nameof(ScatteredRoutesRule)}",
                $"DECK2003_{nameof(ExposedStepRule)}",
                $"DECK2004_{nameof(BusyLambdaRule)}"
            ],
            new DiagnosticAnalyzer[]
                {
                    new UnfillableRecordRule(),
                    new DroppedTaskRule(),
                    new UnansweredRefusalRule(),
                    new RoutePathLineRule(),
                    new ScatteredRoutesRule(),
                    new ExposedStepRule(),
                    new BusyLambdaRule()
                }.SelectMany(rule => rule.SupportedDiagnostics)
                .Select(diagnostic => $"{diagnostic.Id}Rule")
        );
}
