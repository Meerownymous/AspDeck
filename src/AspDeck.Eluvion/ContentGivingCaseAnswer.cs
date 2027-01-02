using System.Text.Json;
using Eluvion;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Replycate;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer that gets the content of a refusal instead of the refusal.
/// </summary>
// Any other value stays as it is. The content only shows what its declared class has.
public sealed class ContentGivingCaseAnswer(ICaseAnswer inner, Func<Type, Type> classAsDeclared) : ICaseAnswer
{
    /// <summary>
    /// Answer to a refusal of the class that the route declares.
    /// </summary>
    public ContentGivingCaseAnswer(ICaseAnswer inner) : this(inner, declared => declared)
    { }

    public IResult Result<T>(T value) =>
        Enumerable
            .Repeat(value, 1)
            .OfType<IRefusal>()
            .Select(refusal =>
                ContentResult(
                    refusal.Content(),
                    Content(classAsDeclared(typeof(T)))
                )
            ).Concat(
                Enumerable
                    .Repeat(value, 1)
                    .Select(inner.Result)
            ).First();

    public void Describe<T>(EndpointBuilder endpoint)
    {
        var content = Content(classAsDeclared(typeof(T)));
        if (content == typeof(string))
            inner.Describe<string>(endpoint);
        else if (content == typeof(object))
            inner.Describe<object>(endpoint);
        else
        {
            inner.Describe<T>(endpoint);
            NameContent(typeof(T), content, endpoint.Metadata);
        }
    }

    private IResult ContentResult(object content, Type declared) =>
        declared == typeof(object) || declared.IsSealed
            ? inner.Result(content)
            : new DeclaredContentResult(json =>
                inner.Result(JsonSerializer.SerializeToElement(content, declared, json))
            );

    private static Type Content(Type value) =>
        value.IsAssignableTo(typeof(IRefusal)) is false
            ? value
            : value.IsInterface || value.Assembly != typeof(IRefusal).Assembly
                ? typeof(object)
                : value.GenericTypeArguments
                    .Append(typeof(string))
                    .First();

    private static void NameContent(Type refusal, Type content, IList<object> metadata)
    {
        foreach (
            var described in
            metadata
                .OfType<IProducesResponseTypeMetadata>()
                .Where(described => described.Type == refusal)
                .ToArray()
        )
            metadata[metadata.IndexOf(described)] =
                new ProducesResponseTypeMetadata(
                    described.StatusCode,
                    content,
                    described.ContentTypes.ToArray()
                );
    }

    private sealed class DeclaredContentResult(Func<JsonSerializerOptions, IResult> jsonAsResult) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext) =>
            jsonAsResult(
                httpContext.RequestServices
                    .GetRequiredService<IOptions<JsonOptions>>()
                    .Value
                    .SerializerOptions
            ).ExecuteAsync(httpContext);
    }
}
