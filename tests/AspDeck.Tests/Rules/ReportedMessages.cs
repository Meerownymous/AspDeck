using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages an analyzer reports for a piece of C#.
/// </summary>
// Code that does not compile throws.
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code) : EnumerableEnvelope<string>(
    new ReportedDiagnostics(analyzer, code)
        .AsMapped(diagnostic => diagnostic.GetMessage())
);
