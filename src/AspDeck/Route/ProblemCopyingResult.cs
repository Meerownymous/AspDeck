using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using JsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace AspDeck.Route;

/// <summary>
/// Result that writes problem details as a copy of their own for each request.
/// </summary>
// Any other result is the same object for all requests, so a stream answers the first one alone.
public sealed class ProblemCopyingResult(IResult inner) : IResult
{
    public Task ExecuteAsync(HttpContext httpContext) =>
        Problems(inner)
            .SelectMany(problem => Copies(problem, httpContext.RequestServices))
            .Select(copy => Results.Problem(copy))
            .FirstOrDefault(inner)
            .ExecuteAsync(httpContext);

    private static IEnumerable<ProblemDetails> Problems(params IResult[] results) =>
    [
        .. results
            .OfType<ProblemHttpResult>()
            .Select(result => result.ProblemDetails),
        .. results
            .OfType<ValidationProblem>()
            .Select(result => result.ProblemDetails)
    ];

    private static IEnumerable<ProblemDetails> Copies(ProblemDetails problem, IServiceProvider services) =>
        new[]
        {
            JsonSerializer.Deserialize<ProblemDetails>(
                JsonSerializer.SerializeToUtf8Bytes<object>(
                    problem,
                    services
                        .GetRequiredService<IOptions<JsonOptions>>()
                        .Value
                        .SerializerOptions
                ),
                JsonSerializerOptions.Web
            )
        }.OfType<ProblemDetails>();
}
