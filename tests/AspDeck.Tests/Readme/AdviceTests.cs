using AspDeck.Snippers;
using AspDeck.Tests.Rules;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Readme;

public sealed class AdviceTests
{
    [Fact]
    public void BeginsWithWholeProgram() =>
        Assert.Empty(new ProgramErrors(new AsText(new AdviceBlocks().First())));

    [Fact]
    public void ShowsPartsThatKeepRules() =>
        Assert.Empty(
            new AdviceBlocks()
                .Skip(1)
                .SelectMany(part =>
                    new DiagnosticAnalyzer[]
                    {
                        new RoutePathLineRule(),
                        new ScatteredRoutesRule(),
                        new ExposedStepRule(),
                        new BusyLambdaRule()
                    }.SelectMany(rule => new ReportedMessages(rule, new AdvisedApp(part)))
                )
        );
}
