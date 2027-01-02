using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Http;

/// <summary>
/// JSON body of a request.
/// </summary>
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
