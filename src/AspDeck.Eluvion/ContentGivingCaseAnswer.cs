using Eluvion;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;

namespace AspDeck.Eluvion;

/// <summary>
/// Answer that gets the content of a refusal instead of the refusal.
/// </summary>
// Any other value stays as it is.
public sealed class ContentGivingCaseAnswer(ICaseAnswer inner) : ICaseAnswer
{
    public IResult Result<T>(T value) =>
        Enumerable
            .Repeat(value, 1)
            .OfType<IRefusal>()
            .Select(refusal => inner.Result(refusal.Content()))
            .Concat(
                Enumerable
                    .Repeat(value, 1)
                    .Select(inner.Result)
            ).First();

    public void Describe<T>(EndpointBuilder endpoint)
    {
        var content = Content(typeof(T));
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

    private static Type Content(Type value) =>
        value.IsAssignableTo(typeof(IRefusal)) is false
            ? value
            : value.Assembly != typeof(IRefusal).Assembly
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
}
