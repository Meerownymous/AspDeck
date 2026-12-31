using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Http;
using AspDeck.Null;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that adds the missing and unreadable values of the JSON in a body to an empty 400 answer.
/// </summary>
// It names at most a hundred values. If the request has JSON inside another text, it names the values of that JSON.
public sealed class RefusedValuesReport() : IngredientEnvelope(
    new AsIngredient(
        Place.BeforeRoute,
        app => app.Use(async (context, next) =>
        {
            var shapes = BodyShapes(context);
            if (shapes.Length > 0)
                context.Request.EnableBuffering();
            await next(context);
            if (IsEmpty400(context.Response))
                foreach (
                    var (json, shape) in
                    TextJsons(context)
                        .Concat(
                            shapes.Select(shape => (context.Request.Body, shape))
                        ).Take(1)
                )
                    await Report(context, json, shape);
        })
    )
)
{
    private const int MAX_REPORTED_VALUES = 100;

    private static JsonTypeInfo[] BodyShapes(HttpContext context) =>
        context.Request.HasJsonContentType()
            ? AcceptedBodies(context)
                .Select(body => Shape(context, body))
                .ToArray()
            : [];

    private static IEnumerable<(Stream Json, JsonTypeInfo Shape)> TextJsons(HttpContext context) =>
        new[]
            {
                context.Features
                    .Get<TextJson>()
            }
            .OfType<TextJson>()
            .Select<TextJson, (Stream, JsonTypeInfo)>(text =>
                (
                    new MemoryStream(
                        Encoding.UTF8.GetBytes(text.Json)
                    ),
                    Shape(context, text.Record)
                )
            );

    private static JsonTypeInfo Shape(HttpContext context, Type record) =>
        context.RequestServices
            .GetRequiredService<IOptions<JsonOptions>>()
            .Value.SerializerOptions.GetTypeInfo(record);

    private static IEnumerable<Type> AcceptedBodies(HttpContext context) =>
        new NullFallback<Endpoint, IEnumerable<Type>>(
            context.GetEndpoint(),
            answering =>
                answering.Metadata
                    .GetOrderedMetadata<IAcceptsMetadata>()
                    .Select(metadata => metadata.RequestType)
                    .OfType<Type>(),
            () => []
        ).Value();

    private static bool IsEmpty400(HttpResponse response) =>
        response is { StatusCode: StatusCodes.Status400BadRequest, HasStarted: false }
        && string.IsNullOrEmpty(response.ContentType);

    private static async Task Report(HttpContext context, Stream json, JsonTypeInfo shape)
    {
        var errors = await ErrorsByPath(json, shape, context.RequestAborted);
        if (errors.Count > 0)
            await Results.Json(
                new HttpValidationProblemDetails(errors),
                JsonSerializerOptions.Web,
                "application/problem+json",
                StatusCodes.Status400BadRequest
            ).ExecuteAsync(context);
    }

    private static async Task<Dictionary<string, string[]>> ErrorsByPath(
        Stream body,
        JsonTypeInfo shape,
        CancellationToken cancel
    )
    {
        var errors = new Dictionary<string, string[]>();
        try
        {
            body.Position = 0;
            using var json =
                await JsonDocument.ParseAsync(
                    body,
                    new JsonDocumentOptions
                    {
                        AllowTrailingCommas = shape.Options.AllowTrailingCommas,
                        CommentHandling = shape.Options.ReadCommentHandling,
                        MaxDepth = shape.Options.MaxDepth
                    },
                    cancel
                );
            errors =
                new RefusedValues(json.RootElement, shape)
                    .Take(MAX_REPORTED_VALUES)
                    .GroupBy(refused => refused.Path, refused => refused.Reason)
                    .ToDictionary(
                        reasons => reasons.Key,
                        reasons =>
                            reasons
                                .Distinct()
                                .ToArray()
                    );
        }
        catch (JsonException)
        {
        }
        catch (IOException)
        {
        }
        catch (ObjectDisposedException)
        {
        }
        catch (NotSupportedException)
        {
        }
        return errors;
    }
}
