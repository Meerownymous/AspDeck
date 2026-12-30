using AspDeck.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Tests.Http;

/// <summary>
/// Page number from the query of a request, or 1.
/// </summary>
public sealed class PageNumber() : RequestValueEnvelope<int>(
    new ParameterRequestValue<int>(keep =>
        (HttpContext request, [FromQuery] int page = 1) => keep(request, page)
    )
);
