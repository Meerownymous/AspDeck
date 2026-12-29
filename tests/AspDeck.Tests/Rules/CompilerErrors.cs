using Microsoft.CodeAnalysis;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Ids of the errors that the compiler reports for a piece of C#.
/// </summary>
public sealed class CompilerErrors(IText code) : EnumerableEnvelope<string>(() =>
    new CodeCompilationScalar(code)
        .Value()
        .GetDiagnostics()
        .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
        .Select(diagnostic => diagnostic.Id)
);
