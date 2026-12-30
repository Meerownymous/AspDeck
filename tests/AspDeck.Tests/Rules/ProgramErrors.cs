using Tonga;
using Tonga.Enumerable;

namespace AspDeck.Tests.Rules;

/// <summary>
/// Ids of the errors that the compiler reports for a whole program in C#.
/// </summary>
// The program is compiled as a library, so CS8805 passes.
public sealed class ProgramErrors(IText program) : EnumerableEnvelope<string>(() =>
    new CompilerErrors(program)
        .Except(["CS8805"])
);
