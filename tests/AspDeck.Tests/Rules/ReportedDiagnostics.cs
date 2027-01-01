using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Diagnostics that an analyzer reports for a piece of C# that references the given projects.
/// </summary>
// It throws if the code does not compile.
public sealed class ReportedDiagnostics(DiagnosticAnalyzer analyzer, IText code, params CSharpCompilation[] projects) : EnumerableEnvelope<Diagnostic>(() =>
{
    var compilation =
        new CodeCompilationScalar(code, projects)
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
            .GetResult();
});
