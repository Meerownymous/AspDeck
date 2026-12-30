using Microsoft.AspNetCore.Http;

namespace AspDeck.Http;

/// <summary>
/// User who sent the request.
/// </summary>
public sealed class LoggedInUser() : RequestValueEnvelope<User>(
    new ParameterRequestValue<User>(keep =>
        (User user, HttpContext request) => keep(request, user)
    )
);
