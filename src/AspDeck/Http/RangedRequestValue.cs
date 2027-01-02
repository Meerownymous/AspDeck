using System.ComponentModel.DataAnnotations;
using System.Numerics;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Number of a request that is refused with 400 if it is outside of a range.
/// </summary>
// The 400 names both ends of the range, which belong to it. If the range has no number or leaves out the fallback of the
// value, it throws when its endpoint is built.
public sealed class RangedRequestValue<T>(RangeAttribute range, IRequestValue<T> inner) : RequestValueEnvelope<T>(
    async request =>
    {
        var read = await inner.Value(request);
        return
            await read.Match(
                async number =>
                    range.IsValid(number)
                        ? number
                        : await Refusal(range, request),
                refused => Task.FromResult<OneOf<T, RefusedRequest>>(refused)
            );
    },
    endpoint =>
    {
        new ProblemDescribingValue<T>(inner)
            .Configure(endpoint);
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(builder => Describe(range, builder));
    }
)
    where T : INumber<T>
{
    /// <summary>
    /// Number from the first to the second given one.
    /// </summary>
    public RangedRequestValue(T min, T max, IRequestValue<T> inner) : this(
        new RangeAttribute(
            typeof(T),
            FormattableString.Invariant($"{min}"),
            FormattableString.Invariant($"{max}")
        ) { ParseLimitsInInvariantCulture = true },
        inner
    )
    { }

    private static async Task<OneOf<T, RefusedRequest>> Refusal(RangeAttribute range, HttpContext request)
    {
        foreach (
            var name in
            new[] { request.GetEndpoint() }
                .OfType<Endpoint>()
                .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<IParameterBindingMetadata>())
                .Where(parameter => HasRange(parameter, range))
                .Select(parameter => parameter.Name)
        )
            await TypedResults
                .ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        [name] =
                        [
                            range.FormatErrorMessage(name)
                        ]
                    }
                ).ExecuteAsync(request);
        return new RefusedRequest(StatusCodes.Status400BadRequest);
    }

    private static bool HasRange(IParameterBindingMetadata parameter, RangeAttribute range) =>
        parameter.ParameterInfo
            .GetCustomAttributes(typeof(ValidationAttribute), false)
            .Any(known => ReferenceEquals(known, range));

    private static void Describe(RangeAttribute range, EndpointBuilder endpoint)
    {
        var parameter =
            endpoint.Metadata
                .OfType<IParameterBindingMetadata>()
                .Last();
        var defaults = Defaults(parameter.ParameterInfo);
        RefuseUselessRange(range, parameter.Name, defaults);
        endpoint.Metadata.Remove(parameter);
        endpoint.Metadata.Add(
            new NamedBindingMetadata(
                parameter.Name,
                new RuledParameter(
                    parameter.ParameterInfo,
                    defaults,
                    range
                )
            )
        );
    }

    private static void RefuseUselessRange(RangeAttribute range, string name, object[] defaults)
    {
        if (
            defaults
                .Append(range.Minimum)
                .Any(number => range.IsValid(number) is false)
        )
            throw new InvalidOperationException(
                FormattableString.Invariant(
                    $"The fallback {defaults[0]} of {name} is outside of its range. {range.FormatErrorMessage(name)}"
                )
            );
    }

    private static object[] Defaults(ParameterInfo parameter) =>
        parameter.HasDefaultValue
            ? new[] { parameter.DefaultValue }
                .OfType<object>()
                .ToArray()
            : [];
}

/// <summary>
/// Smarts for a value of a request.
/// </summary>
public static partial class RequestValueSmarts
{
    /// <summary>
    /// Number of the query that is refused with 400 below the first or above the second given one.
    /// </summary>
    public static IRequestValue<T> Ranged<T>(this QueryValue<T> value, T min, T max) where T : INumber<T> =>
        new RangedRequestValue<T>(min, max, value);

    /// <summary>
    /// Number of the path that is refused with 400 below the first or above the second given one.
    /// </summary>
    public static IRequestValue<T> Ranged<T>(this RouteValue<T> value, T min, T max) where T : INumber<T> =>
        new RangedRequestValue<T>(min, max, value);
}
