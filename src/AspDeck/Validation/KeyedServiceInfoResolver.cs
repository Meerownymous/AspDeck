using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Validation;

namespace AspDeck.Validation;

/// <summary>
/// Resolver that accepts every keyed service of a function without checking it.
/// </summary>
[Experimental("ASP0029")]
public sealed class KeyedServiceInfoResolver : IValidatableInfoResolver
{
    public bool TryGetValidatableTypeInfo(Type type, [NotNullWhen(true)] out IValidatableInfo? validatableInfo)
    {
        validatableInfo = default;
        return false;
    }

    public bool TryGetValidatableParameterInfo(
        ParameterInfo parameterInfo,
        [NotNullWhen(true)] out IValidatableInfo? validatableInfo
    )
    {
        validatableInfo = new PassingInfo();
        return parameterInfo.IsDefined(typeof(FromKeyedServicesAttribute));
    }

    private sealed class PassingInfo : IValidatableInfo
    {
        public Task ValidateAsync(object? value, ValidateContext context, CancellationToken cancel) =>
            Task.CompletedTask;
    }
}
