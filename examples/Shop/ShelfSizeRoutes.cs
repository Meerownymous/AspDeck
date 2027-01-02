using AspDeck.Http;
using AspDeck.Route;

namespace Shop;

/// <summary>
/// Routes that read and change the size of a shelf.
/// </summary>
public sealed class ShelfSizeRoutes(IShelf shelf) : RouteEnvelope(
    new RouteGroup("/settings/shelf",
        new Get("/", () => shelf.Size()),
        new Put("/")
            .Taking(new JsonBody<ShelfSize>())
            .Responding(shelf.Resize, new Ok200(), new Unprocessable422())
    )
);
