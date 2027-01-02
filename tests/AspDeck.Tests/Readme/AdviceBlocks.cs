using Tonga.Enumerable;

namespace AspDeck.Tests.Readme;

/// <summary>
/// C# blocks in the AGENTS.md of the template.
/// </summary>
public sealed class AdviceBlocks() : EnumerableEnvelope<string>(() =>
    File.ReadAllText(Path.Combine("Readme", "AspDeck.Templates", "AGENTS.md"))
        .Split("```csharp")
        .Skip(1)
        .Select(block => block.Split("```")[0])
);
