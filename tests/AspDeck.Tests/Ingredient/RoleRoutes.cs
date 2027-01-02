using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient with one route each for admins, editors and accountants.
/// </summary>
public sealed class RoleRoutes() : IngredientEnvelope(
    new Routes(
        new Open(new RoleAccess("admin"), new Get("/settings", () => "dark")),
        new Open(new RoleAccess("editor"), new Get("/drafts", () => "Green tea")),
        new Open(new RoleAccess("accountant"), new Get("/invoices", () => "Green tea"))
    )
);
