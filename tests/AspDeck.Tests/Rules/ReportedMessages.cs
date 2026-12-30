using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages an analyzer reports for a piece of C#.
/// </summary>
// Code that does not compile throws.
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code) : EnumerableEnvelope<string>(() =>
{
    var compilation =
        new CodeCompilationScalar(code)
            .Value();
    var errors = compilation.GetDiagnostics()
        .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
        .ToArray();
    return errors.Length > 0
        ? throw new ArgumentException($"{errors[0]}")
        : compilation
            .WithAnalyzers(
                ImmutableArray.Create(analyzer)
            ).GetAnalyzerDiagnosticsAsync()
            .GetAwaiter()
            .GetResult()
            .AsMapped(diagnostic => diagnostic.GetMessage());
});
