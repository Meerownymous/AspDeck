using System.ComponentModel;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Eluvion;
using Microsoft.AspNetCore.Http;
using OneOf;
using Replycate;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes whose functions give outcomes of Replycate, and other results.
/// </summary>
public sealed class FunctionOutcomeRoutes() : RouteEnvelope(
    new JoinedRoute(
        new RouteGroup("/union",
            new Get("/{id}", (int id) => Found(id)),
            new Post("/{id}", (int id) => Found(id)),
            new Put("/{id}", (int id) => Found(id)),
            new Patch("/{id}", (int id) => Found(id)),
            new Delete("/{id}", (int id) => Found(id)),
            new HttpMethodRoute("REPORT", "/{id}", (int id) => Found(id))
        ),
        new Get("/task/{id}", (int id) => Task.FromResult<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(id))),
        new Get("/value-task/{id}", (int id) => ValueTask.FromResult<OneOf<Order, NoSuch<int>>>(new NoSuch<int>(id))),
        new Get("/late/{id}",
            async (int id) =>
            {
                await Task.Yield();
                return Found(id);
            }
        ),
        new Get("/done", () => new Done()),
        new Get("/created", () => new Created<EventArgs>(new ProgressChangedEventArgs(9, "secret"))),
        new Get("/missing", () => new NoSuch<int>(7)),
        new Get("/text", () => "tea"),
        new Get("/record", () => new Order(Guid.Empty, "Green tea", 2)),
        new Get("/result", () => Results.Accepted()),
        new Get("/other-union", () => OneOf<string, int>.FromT1(7)),
        new Get("/nothing", () => { }),
        new Get("/task-of-nothing", () => Task.CompletedTask)
    )
)
{
    private static OneOf<Order, NoSuch<int>> Found(int id) =>
        id == 1
            ? new Order(Guid.Empty, "Green tea", 2)
            : new NoSuch<int>(id);
}
