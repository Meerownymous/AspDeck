using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tonga;
using Tonga.Enumerable;
using Tonga.Scalar;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Compilation of a piece of C#, with everything these tests reference.
/// </summary>
// ValidatableType of ASP.NET is experimental in .NET 10, so ASP0029 passes.
public sealed class CodeCompilationScalar(IText code) : ScalarEnvelope<CSharpCompilation>(() =>
    CSharpCompilation.Create(
        nameof(CodeCompilationScalar),
        [
            CSharpSyntaxTree.ParseText(code.Str())
        ],
        $"{AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")}"
            .Split(Path.PathSeparator)
            .AsMapped(path => MetadataReference.CreateFromFile(path)),
        new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            specificDiagnosticOptions: [new("ASP0029", ReportDiagnostic.Suppress)]
        )
    )
);
