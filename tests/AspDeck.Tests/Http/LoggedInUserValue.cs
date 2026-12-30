using AspDeck.Http;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// User who sent the request.
/// </summary>
public sealed class LoggedInUserValue() : RequestValueEnvelope<User>(
    new ParameterRequestValue<User>(
        keep => (User user, HttpContext request) => keep(request, user)
    )
);
