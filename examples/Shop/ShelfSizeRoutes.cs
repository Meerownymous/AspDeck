using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;

namespace Shop;

/// <summary>
/// Routes that read and change the size of a shelf.
/// </summary>
public sealed class ShelfSizeRoutes(IShelf shelf) : RouteEnvelope(
    new RouteGroup("/settings",
        new Get("/shelf", () => shelf.Size()),
        new Put("/shelf")
            .Taking(new JsonBody<ShelfSize>())
            .Responding(shelf.Resize, new Ok(), new Unprocessable())
    )
);
