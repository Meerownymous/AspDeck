using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that send back a color, or an access with flags, from each place in a request.
/// </summary>
public sealed class ColorRoutes() : RouteEnvelope(
    new JoinedRoute(
        new RouteGroup("/body",
            new Post("/one", (Dictionary<string, Color> colors) => colors),
            new Post("/optional", (Dictionary<string, Color?> colors) => colors),
            new Post("/several", (Dictionary<string, Color[]> colors) => colors),
            new Post("/key", (Dictionary<Color, int> liters) => liters),
            new Post("/flags", (Dictionary<string, FileAccess> accesses) => accesses)
        ),
        new Get("/path/{color}", (Color color) => $"{color}"),
        new Get("/renamed/{shade}", ([FromRoute(Name = "shade")] Color color) => $"{color}"),
        new Get("/query", (Color color) => $"{color}"),
        new Get("/optional", (Color? color) => $"{color}"),
        new Get("/default", (Color color = Color.Blue) => $"{color}"),
        new Get("/several", (Color[] color) => string.Join("+", color)),
        new Get("/named", ([FromQuery(Name = "color")] Color shade) => $"{shade}"),
        new Get("/record", ([AsParameters] ColorChoice choice) => $"{choice.Color}"),
        new Get("/header", ([FromHeader(Name = "X-Color")] Color color) => $"{color}"),
        new Get("/headers", ([FromHeader(Name = "X-Color")] Color[] color) => string.Join("+", color)),
        new Post("/form",
            new AsHttpAnswer(
                ([FromForm] Color color) => $"{color}",
                endpoint => endpoint.DisableAntiforgery()
            )
        ),
        new Post("/token", ([FromForm] Color color) => $"{color}"),
        new Put("/repainted/{color}", ([FromRoute(Name = "color")] string old, [FromBody] Color color) => $"{old} in {color}"),
        new Get("/flags", (FileAccess access) => $"{access}"),
        new Get("/value")
            .Taking(
                new ParameterRequestValue<Color>(keep =>
                    ([FromQuery] Color color, HttpContext request) => keep(request, color)
                )
            ).Responding(color => $"{color}", new Ok200())
    )
);
