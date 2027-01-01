using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages that an analyzer reports for a piece of C# that references the given projects.
/// </summary>
// It throws if the code does not compile.
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code, params CSharpCompilation[] projects) : EnumerableEnvelope<string>(
    new ReportedDiagnostics(analyzer, code, projects)
        .AsMapped(diagnostic => diagnostic.GetMessage())
);
