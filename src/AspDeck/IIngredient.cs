using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Piece an app is put together from.
/// </summary>
public interface IIngredient
{
    /// <summary>
    /// Builder with the services and settings of this piece.
    /// </summary>
    WebApplicationBuilder Configured(WebApplicationBuilder builder);

    /// <summary>
    /// Built app with the middleware and routes of this piece.
    /// </summary>
    WebApplication Configured(WebApplication app);
}