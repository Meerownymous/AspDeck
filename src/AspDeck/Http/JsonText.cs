using System.IO.Pipelines;
using System.Net.Mime;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using OneOf;

namespace AspDeck.Http;

/// <summary>
/// Record in the JSON of another value's text.
/// </summary>
// It has the same rules for JSON and refuses the same values as a JsonBody.
public sealed class JsonText<T>(IRequestValue<string> json) : RequestValueEnvelope<T>(
    new ProblemDescribingValue<T>(
        new TextReadingValue(
            json,
            new ParameterRequestValue<T>(
                keep => ([FromBody] T value, HttpContext request) => keep(request, value),
                (_, _) => { }
            )
        )
    )
)
    where T : notnull
{
    private sealed class TextReadingValue(
        IRequestValue<string> json,
        IRequestValue<T> body
    ) : RequestValueEnvelope<T>(
        async request =>
        {
            var read = await json.Value(request);
            return
                await read.Match(
                    text =>
                    {
                        request.Features.Set(new TextJson(text, typeof(T)));
                        return
                            body.Value(
                                WithBody(text, request)
                            );
                    },
                    refused => Task.FromResult<OneOf<T, RefusedRequest>>(refused)
                );
        },
        endpoint =>
        {
            body.Configure(endpoint);
            json.Configure(endpoint);
        }
    )
    {
        private static HttpContext WithBody(string json, HttpContext request)
        {
            var utf8 = Encoding.UTF8.GetBytes(json);
            var features = new FeatureCollection(request.Features);
            features.Set<IHttpRequestFeature>(
                new HttpRequestFeature
                {
                    Method = request.Request.Method,
                    Body = new MemoryStream(utf8),
                    Headers =
                        new HeaderDictionary
                        {
                            [HeaderNames.ContentType] = MediaTypeNames.Application.Json,
                            [HeaderNames.ContentLength] = $"{utf8.Length}"
                        }
                }
            );
            features.Set<IHttpRequestBodyDetectionFeature>(new BodyAnnouncingFeature());
            features.Set<IRequestBodyPipeFeature>(
                new TextPipeFeature(
                    PipeReader.Create(new(utf8))
                )
            );
            return new DefaultHttpContext(features) { RequestServices = request.RequestServices };
        }
    }

    private sealed class BodyAnnouncingFeature : IHttpRequestBodyDetectionFeature
    {
        public bool CanHaveBody => true;
    }

    private sealed record TextPipeFeature(PipeReader Reader) : IRequestBodyPipeFeature;
}
