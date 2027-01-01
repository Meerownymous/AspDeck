using System.Text.Json;
using AspDeck.Null;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Value read from JSON that is refused with 400 if it is a list with a null in it.
/// </summary>
// It doesn't look into a record. A list of nullable structs may hold null.
public sealed class NullItemRefusingValue<T>(IRequestValue<T> inner) : RequestValueEnvelope<T>(
    async request =>
        (
            await inner.Value(request)
        ).Match<OneOf<T, RefusedRequest>>(
            value =>
                HoldsNull(value, request)
                    ? new RefusedRequest(StatusCodes.Status400BadRequest)
                    : value,
            refused => refused
        ),
    inner.Configure
)
    where T : notnull
{
    private static bool HoldsNull(T value, HttpContext request)
    {
        var options =
            request.RequestServices
                .GetRequiredService<IOptions<JsonOptions>>()
                .Value.SerializerOptions;
        return
            options.RespectNullableAnnotations
            && new NullItemChecks(
                options.GetTypeInfo(typeof(T)),
                []
            ).Any(holdNull => holdNull([value]));
    }
}
