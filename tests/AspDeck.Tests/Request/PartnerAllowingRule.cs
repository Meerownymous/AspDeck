using AspDeck.Request;

namespace AspDeck.Tests.Request;

/// <summary>
/// Request rule that also allows the page https://partner.example.
/// </summary>
public sealed class PartnerAllowingRule(IRequestRule inner) : RequestRuleEnvelope(async request =>
    request.Request.Headers.Origin == "https://partner.example"
    || await inner.Allows(request)
);
