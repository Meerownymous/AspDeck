using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Text that the body of a request has as Base64 of UTF-8.
/// </summary>
// It takes every content type. A body that isn't Base64 gets a 400. If two values take the body, or if the HTTP method
// has none, such as GET, it throws when its endpoint is built.
public sealed class Base64Body() : RequestValueEnvelope<string>(
    new BodyExpectingValue<string>(
        nameof(Base64Body),
        new DecodedBody()
    )
)
{
    private sealed class DecodedBody() : RequestValueEnvelope<string>(
        async request =>
        {
            using var body = new StreamReader(request.Request.Body);
            return
                Decoded(
                    await body.ReadToEndAsync(request.RequestAborted)
                );
        },
        endpoint =>
        {
            IEndpointConventionBuilder conventions = endpoint;
            conventions.Add(builder => RefuseSecondBody(builder.Metadata));
            endpoint
                .Accepts<string>("*/*")
                .Produces(StatusCodes.Status400BadRequest);
        }
    )
    {
        private const char BYTE_ORDER_MARK = '\uFEFF';

        private static void RefuseSecondBody(IEnumerable<object> metadata)
        {
            if (
                metadata
                    .OfType<IAcceptsMetadata>()
                    .Any()
            )
                throw new InvalidOperationException("It takes the body twice. Take one value from it.");
        }

        private static OneOf<string, RefusedRequest> Decoded(string base64)
        {
            var bytes = new byte[base64.Length];
            return
                Convert.TryFromBase64String(base64, bytes, out var length)
                    ? Encoding.UTF8
                        .GetString(bytes, 0, length)
                        .TrimStart(BYTE_ORDER_MARK)
                    : new RefusedRequest(StatusCodes.Status400BadRequest);
        }
    }
}
