using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.Validation;

namespace AspDeck.Tests.Validation;

/// <summary>
/// Resolver with rules that every value passes.
/// </summary>
public sealed class LenientInfoResolver : IValidatableInfoResolver
{
    public bool TryGetValidatableTypeInfo(Type type, [NotNullWhen(true)] out IValidatableInfo? validatableInfo)
    {
        validatableInfo = new LenientInfo();
        return true;
    }

    public bool TryGetValidatableParameterInfo(
        ParameterInfo parameterInfo,
        [NotNullWhen(true)] out IValidatableInfo? validatableInfo
    )
    {
        validatableInfo = new LenientInfo();
        return true;
    }

    private sealed class LenientInfo : IValidatableInfo
    {
        public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel) =>
            Task.CompletedTask;
    }
}
