using Microsoft.AspNetCore.Builder;

namespace AspDeck;

/// <summary>
/// Piece an app is put together from.
/// </summary>
public interface IIngredient
{
    /// <summary>
    /// Adds the services and settings of this piece.
    /// </summary>
    void Configure(WebApplicationBuilder builder);

    /// <summary>
    /// Adds what this piece does at the given place, or nothing.
    /// </summary>
    void Configure(WebApplication app, Place place);
}
