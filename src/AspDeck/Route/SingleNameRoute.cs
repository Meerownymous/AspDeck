using AspDeck.Http;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Primitives;

namespace AspDeck.Route;

/// <summary>
/// Route that only takes exactly one name for an enum without Flags from a path, a query, a header or a form.
/// </summary>
// It puts any other text into quotes, and ASP.NET refuses it like an unknown name. ASP.NET itself also takes a number, and
// adds up the numbers of several names. A RouteEnum checks its text itself.
public sealed class SingleNameRoute(IRoute inner) : RouteEnvelope(
    inner.Configure,
    endpoints =>
    {
        var group = endpoints.MapGroup("");
        IEndpointConventionBuilder conventions = group;
        conventions.Finally(QuoteOtherTexts);
        inner.Map(group);
    }
)
{
    private static void QuoteOtherTexts(EndpointBuilder endpoint)
    {
        var parameters =
            EnumParameters(endpoint)
                .ToArray();
        if (parameters.Length > 0 && endpoint.RequestDelegate is { } answer)
            endpoint.RequestDelegate = async request =>
            {
                foreach (var parameter in parameters)
                    await QuoteOtherText(request, parameter);
                await answer(request);
            };
    }

    private static IEnumerable<EnumParameter> EnumParameters(EndpointBuilder endpoint)
    {
        var placeholders =
            new[] { endpoint }
                .OfType<RouteEndpointBuilder>()
                .SelectMany(route => route.RoutePattern.Parameters)
                .Select(placeholder => placeholder.Name)
                .ToArray();
        return
            endpoint.Metadata
                .OfType<IParameterBindingMetadata>()
                .Except(
                    endpoint.Metadata
                        .OfType<NamedBindingMetadata>()
                ).Where(parameter => IsInBody(parameter) is false)
                .SelectMany(parameter =>
                    SingleNamed(parameter.ParameterInfo.ParameterType)
                        .Select(names =>
                            Source(
                                parameter,
                                placeholders,
                                Enum.GetNames(names)
                            )
                        )
                );
    }

    private static bool IsInBody(IParameterBindingMetadata parameter) =>
        parameter.ParameterInfo
            .GetCustomAttributes(true)
            .OfType<IFromBodyMetadata>()
            .Any();

    private static IEnumerable<Type> SingleNamed(Type declared)
    {
        var item =
            new[] { declared.GetElementType(), declared }
                .OfType<Type>()
                .First();
        return
            new[] { Nullable.GetUnderlyingType(item), item }
                .OfType<Type>()
                .Take(1)
                .Where(single => single.IsEnum && single.IsDefined(typeof(FlagsAttribute), false) is false);
    }

    private static EnumParameter Source(
        IParameterBindingMetadata parameter, string[] placeholders, string[] names
    )
    {
        var attributes = parameter.ParameterInfo.GetCustomAttributes(true);
        var isSeveral = parameter.ParameterInfo.ParameterType.IsArray;
        return
            attributes
                .OfType<IFromRouteMetadata>()
                .Select(route => (Place: TextPlace.Path, route.Name))
                .Concat(
                    attributes
                        .OfType<IFromQueryMetadata>()
                        .Select(query => (Place: TextPlace.Query, query.Name))
                ).Concat(
                    attributes
                        .OfType<IFromHeaderMetadata>()
                        .Select(header => (Place: TextPlace.Header, header.Name))
                ).Concat(
                    attributes
                        .OfType<IFromFormMetadata>()
                        .Select(form => (Place: TextPlace.Form, form.Name))
                ).Append(
                    (
                        Place: placeholders.Contains(parameter.Name, StringComparer.OrdinalIgnoreCase)
                            ? TextPlace.Path
                            : TextPlace.Query,
                        Name: parameter.Name
                    )
                ).Select(source =>
                    new EnumParameter(
                        source.Place,
                        string.IsNullOrEmpty(source.Name) ? parameter.Name : source.Name,
                        names,
                        isSeveral
                    )
                ).First();
    }

    private static async Task QuoteOtherText(HttpContext request, EnumParameter parameter)
    {
        switch (parameter.Place)
        {
            case TextPlace.Path:
                if (HasOtherText(new StringValues($"{request.Request.RouteValues[parameter.Name]}"), parameter))
                    request.Request.RouteValues[parameter.Name] =
                        $"'{request.Request.RouteValues[parameter.Name]}'";
                break;
            case TextPlace.Query:
                if (HasOtherText(request.Request.Query[parameter.Name], parameter))
                    request.Features.Set<IQueryFeature>(
                        new QueryFeature(
                            new QueryCollection(WithQuotes(request.Request.Query, parameter.Name))
                        )
                    );
                break;
            case TextPlace.Header:
                if (HasOtherText(request.Request.Headers[parameter.Name], parameter))
                    request.Request.Headers[parameter.Name] = Quoted(request.Request.Headers[parameter.Name]);
                break;
            default:
                await QuoteOtherForm(request, parameter);
                break;
        }
    }

    private static async Task QuoteOtherForm(HttpContext request, EnumParameter parameter)
    {
        if (HasWrongAntiforgeryToken(request) is false
            && request.Request.HasFormContentType
            && await IsReadable(request)
        )
        {
            var form = request.Request.Form;
            if (HasOtherText(form[parameter.Name], parameter))
                request.Request.Form =
                    new FormCollection(
                        WithQuotes(form, parameter.Name),
                        form.Files
                    );
        }
    }

    private static bool HasWrongAntiforgeryToken(HttpContext request) =>
        request.Features.Get<IAntiforgeryValidationFeature>() is { IsValid: false };

    private static async Task<bool> IsReadable(HttpContext request)
    {
        var isReadable = true;
        try
        {
            await request.Request.ReadFormAsync(request.RequestAborted);
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
            isReadable = false;
        }
        return isReadable;
    }

    private static bool HasOtherText(StringValues texts, EnumParameter parameter) =>
        (parameter.IsSeveral ? Texts(texts, parameter.Place) : [$"{texts}"])
            .Any(text => text.Length > 0 && parameter.Names.Contains(text.Trim()) is false);

    private static IEnumerable<string> Texts(StringValues texts, TextPlace place) =>
        texts
            .OfType<string>()
            .SelectMany(text => place == TextPlace.Header ? text.Split(',') : [text]);

    private static Dictionary<string, StringValues> WithQuotes(
        IEnumerable<KeyValuePair<string, StringValues>> values, string name
    ) =>
        values.ToDictionary(
            value => value.Key,
            value =>
                value.Key.Equals(name, StringComparison.OrdinalIgnoreCase)
                    ? Quoted(value.Value)
                    : value.Value,
            StringComparer.OrdinalIgnoreCase
        );

    private static StringValues Quoted(StringValues texts) => new($"'{texts}'");

    private enum TextPlace
    {
        Path,
        Query,
        Header,
        Form
    }

    private sealed record EnumParameter(TextPlace Place, string Name, string[] Names, bool IsSeveral);
}
