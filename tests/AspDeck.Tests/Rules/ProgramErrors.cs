using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Ids of the errors that the compiler reports for a whole program in C#.
/// </summary>
// The program is compiled as a library, so we ignore CS8805.
public sealed class ProgramErrors(IText program) : EnumerableEnvelope<string>(() =>
    new CompilerErrors(program)
        .Except(["CS8805"])
);
