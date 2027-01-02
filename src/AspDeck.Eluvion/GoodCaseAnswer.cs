using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Usual answer to a good outcome of the declared class.
/// </summary>
// Done gets a 200 without a body, Created a 201 and Accepted a 202 with their content, and any other outcome a 200 with the
// outcome. The body is JSON and only shows what the declared class has.
public sealed class GoodCaseAnswer(Type declared) : ICaseAnswer
{
    private readonly (Type Outcome, int Status)[] usualStatuses =
    [
        (typeof(Created<>), StatusCodes.Status201Created),
        (typeof(Accepted<>), StatusCodes.Status202Accepted)
    ];

    public IResult Result<T>(T value) =>
        declared == typeof(Done)
            ? Results.StatusCode(StatusCodes.Status200OK)
            : IsWrapped()
                ? new WrappedJsonResult<T>(value, declared, Status())
                : new JsonResult<T>(value, declared, Status());

    public void Describe<T>(EndpointBuilder endpoint) =>
        endpoint.Metadata.Add(
            declared == typeof(Done)
                ? new ProducesResponseTypeMetadata(Status(), typeof(void))
                : new ProducesResponseTypeMetadata(
                    Status(),
                    IsWrapped() ? declared.GenericTypeArguments[0] : declared,
                    ["application/json"]
                )
        );

    private bool IsWrapped() => Status() != StatusCodes.Status200OK;

    private int Status() =>
        usualStatuses
            .Where(usual => declared.IsGenericType && declared.GetGenericTypeDefinition() == usual.Outcome)
            .Select(usual => usual.Status)
            .Append(StatusCodes.Status200OK)
            .First();

    private sealed class JsonResult<T>(T value, Type declared, int status) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            httpContext.Response.StatusCode = status;
            return httpContext.Response.WriteAsJsonAsync(value, declared);
        }
    }

    private sealed class WrappedJsonResult<T>(T value, Type declared, int status) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            var content =
                httpContext.RequestServices
                    .GetRequiredService<IOptions<JsonOptions>>()
                    .Value
                    .SerializerOptions
                    .GetTypeInfo(declared)
                    .Properties
                    .Single();
            return
                Enumerable
                    .Repeat(content.Get, 1)
                    .OfType<Func<object, object?>>()
                    .SelectMany(valueAsContent =>
                        Enumerable
                            .Repeat(value, 1)
                            .OfType<object>()
                            .Select(valueAsContent)
                    ).Select(unwrapped => new JsonResult<object?>(unwrapped, content.PropertyType, status))
                    .First()
                    .ExecuteAsync(httpContext);
        }
    }
}
