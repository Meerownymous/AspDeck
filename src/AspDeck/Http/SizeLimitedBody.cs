using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Http;

/// <summary>
/// Value of a request whose body has at most the given number of bytes.
/// </summary>
// A larger body gets a 413. If the route has several limits, the smallest one counts. The server also counts the bytes
// between the chunks of a body that arrives in chunks. If the limit isn't above zero, it throws when its route is added
// to the app.
public sealed class SizeLimitedBody<T>(int maxBytes, IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    endpoint =>
    {
        RefuseUselessLimit(maxBytes);
        inner.Configure(endpoint);
        IEndpointConventionBuilder conventions = endpoint;
        conventions.Add(builder =>
            builder.Metadata.Add(
                new RequestSizeLimitAttribute(
                    SmallestLimit(maxBytes, builder.Metadata)
                )
            )
        );
        endpoint.Produces(StatusCodes.Status413PayloadTooLarge);
    }
)
{
    private static long SmallestLimit(int maxBytes, IEnumerable<object> metadata) =>
        metadata
            .OfType<IRequestSizeLimitMetadata>()
            .Select(limit => limit.MaxRequestBodySize)
            .OfType<long>()
            .Append(maxBytes)
            .Min();

    private static void RefuseUselessLimit(int maxBytes)
    {
        if (maxBytes < 1)
            throw new InvalidOperationException(
                $"The SizeLimitedBody allows {maxBytes} bytes. It needs one byte at least."
            );
    }
}

/// <summary>
/// Smarts for a value of a request.
/// </summary>
public static partial class RequestValueSmarts
{
    /// <summary>
    /// JSON body with at most the given number of bytes.
    /// </summary>
    public static IRequestValue<T> SizeLimited<T>(this JsonBody<T> body, int maxBytes) where T : notnull =>
        new SizeLimitedBody<T>(maxBytes, body);
}
