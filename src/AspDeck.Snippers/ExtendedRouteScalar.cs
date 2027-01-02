using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Snippers.Boilerplate;

namespace AspDeck.Snippers;

/// <summary>Route at the start of a chain of calls that AspDeck has for routes.</summary>
public sealed class ExtendedRouteScalar(IOperation route) : ScalarEnvelope<IOperation>(() => Extended(route))
{
    private static IOperation Extended(IOperation route) =>
        route switch
        {
            IConversionOperation conversion => Extended(conversion.Operand),
            IInvocationOperation { Instance: { } receiver } call when IsOfAspDeck(call) => Extended(receiver),
            IInvocationOperation { Instance: null, TargetMethod.IsExtensionMethod: true } call when IsOfAspDeck(call) =>
                Extended(
                    call.Arguments
                        .Single(argument => argument.Parameter is { Ordinal: 0 })
                        .Value
                ),
            _ => route
        };

    private static bool IsOfAspDeck(IInvocationOperation call) =>
        $"{call.TargetMethod.ContainingNamespace}."
            .StartsWith("AspDeck.");
}
