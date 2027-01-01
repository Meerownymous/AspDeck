using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Tonga;
using Tonga.Enumerable;
using Tonga.Scalar;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Compilation of a piece of C#, with all references these tests have and the given projects.
/// </summary>
public sealed class CodeCompilationScalar(IText code, params CSharpCompilation[] projects) : ScalarEnvelope<CSharpCompilation>(() =>
    CSharpCompilation.Create(
        $"{nameof(CodeCompilationScalar)}{projects.Length}",
        [
            CSharpSyntaxTree.ParseText(code.Str())
        ],
        [
            .. $"{AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")}"
                .Split(Path.PathSeparator)
                .AsMapped(path => MetadataReference.CreateFromFile(path)),
            .. projects.Select(project => project.ToMetadataReference())
        ],
        new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
    )
);
