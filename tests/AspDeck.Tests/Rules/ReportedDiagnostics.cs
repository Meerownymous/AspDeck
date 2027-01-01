using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Diagnostics that an analyzer reports for a piece of C# that references the given projects.
/// </summary>
// It throws if the code does not compile. The code doesn't see the project of the tests.
public sealed class ReportedDiagnostics(DiagnosticAnalyzer analyzer, IText code, params MetadataReference[] projects) : EnumerableEnvelope<Diagnostic>(() =>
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
            .RemoveReferences(
                compilation.References.Where(reference => $"{reference.Display}".EndsWith("AspDeck.Tests.dll"))
            ).WithAnalyzers(
                ImmutableArray.Create(analyzer)
            ).GetAnalyzerDiagnosticsAsync()
            .GetAwaiter()
            .GetResult();
});
