using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Http;

/// <summary>
/// JSON body of a request.
/// </summary>
// If the body can't be read, the request is refused, just like for a function that takes the same record. If two values
// take the body, or if the HTTP method has none, such as GET, it throws when its endpoint is built.
public sealed class JsonBody<T>() : RequestValueEnvelope<T>(
    new BodyExpectingValue<T>(
        nameof(JsonBody<>),
        new ProblemDescribingValue<T>(
            new IncompleteListRefusingValue<T>(
                new ParameterRequestValue<T>(keep =>
                    ([FromBody] T body, HttpContext request) => keep(request, body)
                )
            )
        )
    )
)
    where T : notnull;
