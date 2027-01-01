using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that take a JSON body with an HTTP method that normally has none, each with its method and path.
/// </summary>
public sealed class BodyTakingRoutes : TheoryData<string, IRoute>
{
    public BodyTakingRoutes()
    {
        Add(
            "GET /todos",
            new Get("/todos")
                .Taking(new JsonBody<NewTodo>())
                .Responding(todo => todo, new Ok200())
        );
        Add(
            "DELETE /todos",
            new Delete("/todos")
                .Taking(new JsonBody<NewTodo>())
                .Responding(todo => todo, new Ok200())
        );
        Add(
            "GET /two/{a}",
            new Get("/two/{a}")
                .Taking(new RouteValue<int>("a"), new JsonBody<NewTodo>())
                .Responding((_, todo) => todo, new Ok200())
        );
        Add(
            "DELETE /three/{a}",
            new Delete("/three/{a}")
                .Taking(new RouteValue<int>("a"), new JsonBody<NewTodo>(), new RouteValue<int>("a"))
                .Responding((_, todo, _) => todo, new Ok200())
        );
        Add(
            "GET /four/{a}",
            new Get("/four/{a}")
                .Taking(
                    new RouteValue<int>("a"),
                    new RouteValue<int>("a"),
                    new RouteValue<int>("a"),
                    new JsonBody<NewTodo>()
                ).Responding((_, _, _, todo) => todo, new Ok200())
        );
        Add(
            "GET /five/{a}",
            new Get("/five/{a}")
                .Taking(
                    new RouteValue<int>("a"),
                    new RouteValue<int>("a"),
                    new RouteValue<int>("a"),
                    new RouteValue<int>("a"),
                    new JsonBody<NewTodo>()
                ).Responding((_, _, _, _, todo) => todo, new Ok200())
        );
        Add(
            "GET /use-case",
            new Get("/use-case",
                new WishNoting<NewTodo>([])
                    .Taking(new JsonBody<NewTodo>())
                    .Responding(new Ok200(), new NotFound404())
            )
        );
        Add(
            "DELETE /use-case/{a}",
            new Delete("/use-case/{a}",
                new WishNoting<NewTodo>([])
                    .Taking(
                        new RouteValue<int>("a"),
                        new JsonBody<NewTodo>(),
                        (_, todo) => todo
                    ).Responding(new Ok200(), new NotFound404())
            )
        );
        Add(
            "GET /shop/list/todos",
            new RouteGroup("/shop",
                new RouteGroup("/list",
                    new Get("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(todo => todo, new Ok200())
                )
            )
        );
        foreach (var method in new[] { "GET", "DELETE", "HEAD", "OPTIONS", "TRACE", "CONNECT" })
            Add(
                $"{method} /method",
                new HttpMethodRoute(
                    method,
                    "/method",
                    new WishNoting<NewTodo>([])
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(new Ok200(), new NotFound404())
                )
            );
    }
}
