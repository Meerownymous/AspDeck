using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Messages an analyzer reports for a piece of C#.
/// </summary>
// Code that does not compile throws, for an analyzer finds nothing in it.
public sealed class ReportedMessages(DiagnosticAnalyzer analyzer, IText code) : EnumerableEnvelope<string>(() =>
{
    var compilation =
        CSharpCompilation.Create(
            nameof(ReportedMessages),
            [
                CSharpSyntaxTree.ParseText(code.Str())
            ],
            $"{AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")}"
                .Split(Path.PathSeparator)
                .AsMapped(path => MetadataReference.CreateFromFile(path)),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
        );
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
