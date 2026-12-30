using Tonga.Text;

namespace AspDeck.Tests.Readme;

/// <summary>
/// First C# program in the README of a package.
/// </summary>
public sealed class FirstProgram(string package) : TextEnvelope(
    new AsText(() =>
        File.ReadAllText(Path.Combine("Readme", package, "README.md"))
            .Split("```csharp")[1]
            .Split("```")[0]
    )
);
