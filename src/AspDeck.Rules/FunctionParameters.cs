using System.Collections;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AspDeck.Rules;

/// <summary>
/// Parameters of each lambda and method group in the operations, with their locations in the code.
/// </summary>
// If a parameter is declared elsewhere, it gets the location of its operation.
public sealed class FunctionParameters(IEnumerable<IOperation> operations)
    : IEnumerable<(IParameterSymbol Parameter, Location Location)>
{
    public IEnumerator<(IParameterSymbol Parameter, Location Location)> GetEnumerator() =>
        operations
            .SelectMany(operation =>
                LambdasAndMethodGroups(operation)
                    .SelectMany(function => function.Parameters)
                    .Select(parameter => (parameter, OwnOrOperationLocation(parameter, operation.Syntax)))
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<IMethodSymbol> LambdasAndMethodGroups(IOperation operation) =>
        new[] { operation }
            .OfType<IAnonymousFunctionOperation>()
            .Select(function => function.Symbol)
            .Concat(
                new[] { operation }
                    .OfType<IMethodReferenceOperation>()
                    .Select(reference => reference.Method)
            ).Concat(
                new[] { operation }
                    .Where(_ =>
                        operation.Kind
                            is OperationKind.Argument
                            or OperationKind.Return
                            or OperationKind.Conversion
                            or OperationKind.DelegateCreation
                    ).SelectMany(outer => outer.ChildOperations)
                    .SelectMany(LambdasAndMethodGroups)
            );

    private static Location OwnOrOperationLocation(IParameterSymbol parameter, SyntaxNode operation) =>
        parameter.Locations
            .Where(location => location.SourceTree == operation.SyntaxTree && operation.Span.Contains(location.SourceSpan))
            .Append(operation.GetLocation())
            .First();
}
