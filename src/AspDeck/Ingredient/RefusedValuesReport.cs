using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that fills an empty 400 with the missing and unreadable values of a JSON body.
/// </summary>
// It names a hundred at most.
public sealed class RefusedValuesReport() : IngredientEnvelope(
    new AsIngredient(
        Place.BeforeRoute,
        app => app.Use(async (context, next) =>
        {
            var shapes = BodyShapes(context);
            // The route reads the body first, and the report reads it again.
            if (shapes.Length > 0)
                context.Request.EnableBuffering();
            await next(context);
            if (shapes.Length > 0 && IsEmpty400(context.Response))
                await Report(context, shapes[0]);
        })
    )
)
{
    private const int MAX_REPORTED_VALUES = 100;

    private static JsonTypeInfo[] BodyShapes(HttpContext context) =>
        context.Request.HasJsonContentType()
            ? AcceptedBodies(context)
                .Select(
                    context.RequestServices
                        .GetRequiredService<IOptions<JsonOptions>>()
                        .Value.SerializerOptions.GetTypeInfo
                ).ToArray()
            : [];

    private static IEnumerable<Type> AcceptedBodies(HttpContext context) =>
        // ASP.NET has null here for a request no route answers.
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

    private static async Task Report(HttpContext context, JsonTypeInfo shape)
    {
        var errors = await ErrorsByPath(context.Request.Body, shape, context.RequestAborted);
        if (errors.Count > 0)
            // The JSON rules of the app may be unable to write this answer.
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
        CancellationToken cancellation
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
                    cancellation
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
            // A body that is no JSON has no values to name.
        }
        catch (IOException)
        {
            // A body that broke off has none either.
        }
        catch (ObjectDisposedException)
        {
            // Middleware closed the body.
        }
        catch (NotSupportedException)
        {
            // Middleware put a body in its place that is read once.
        }
        return errors;
    }
}
