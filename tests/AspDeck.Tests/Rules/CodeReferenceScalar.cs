using Microsoft.CodeAnalysis;
using Tonga;
using Tonga.Scalar;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Reference to a built project with a piece of C#.
/// </summary>
public sealed class CodeReferenceScalar(IText code) : ScalarEnvelope<MetadataReference>(() =>
{
    using var image = new MemoryStream();
    var built =
        new CodeCompilationScalar(code)
            .Value()
            .Emit(image);
    return built.Success
        ? MetadataReference.CreateFromImage(image.ToArray())
        : throw new ArgumentException($"{built.Diagnostics[0]}");
});
