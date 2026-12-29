using Microsoft.AspNetCore.Mvc;
using Tonga;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Controller of ASP.NET that answers with a text at /shop.
/// </summary>
[ApiController]
public sealed class ShopController : IText
{
    [HttpGet("/shop")]
    public string Str() => "Green tea";
}
