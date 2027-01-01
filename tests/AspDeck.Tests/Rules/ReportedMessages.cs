using Microsoft.CodeAnalysis.Diagnostics;
using Snippers.Boilerplate.Testing;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages that an analyzer reports for a piece of C#, including compiler errors.
/// </summary>
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code) : EnumerableEnvelope<string>(
    new ReportedDiagnostics(analyzer, code.Str())
        .AsMapped(diagnostic => diagnostic.GetMessage())
);
