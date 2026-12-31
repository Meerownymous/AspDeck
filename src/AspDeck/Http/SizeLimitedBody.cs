using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Http;

/// <summary>
/// Value of a request whose body has at most the given number of bytes.
/// </summary>
// A larger body gets a 413. The server also counts the bytes between the chunks of a body that arrives in chunks. If
// the limit isn't above zero, it throws when its route is added to the app.
public sealed class SizeLimitedBody<T>(int maxBytes, IRequestValue<T> inner) : RequestValueEnvelope<T>(
    inner.Value,
    endpoint =>
    {
        RefuseUselessLimit(maxBytes);
        inner.Configure(endpoint);
        endpoint
            .WithMetadata(new RequestSizeLimitAttribute(maxBytes))
            .Produces(StatusCodes.Status413PayloadTooLarge);
    }
)
{
    private static void RefuseUselessLimit(int maxBytes)
    {
        if (maxBytes < 1)
            throw new InvalidOperationException(
                $"The SizeLimitedBody allows {maxBytes} bytes. It needs one byte at least."
            );
    }
}
