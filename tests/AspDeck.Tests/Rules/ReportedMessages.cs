using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages that an analyzer reports for a piece of C#.
/// </summary>
// It throws if the code does not compile.
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code) : EnumerableEnvelope<string>(
    new ReportedDiagnostics(analyzer, code)
        .AsMapped(diagnostic => diagnostic.GetMessage())
);
