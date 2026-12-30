using AspDeck;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using Todos;
using Todos.UseCases;

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new TodoRoutes(new RamTodos())
    )
).RunAsync();

/// <summary>
/// Routes that read and change todos.
/// </summary>
public sealed class TodoRoutes(ITodos todos) : RouteEnvelope(
    new JoinedRoute(
        new Get("/todos",
            new TodoListing(todos)
        ),
        new Get("/todos/{id}",
            new TodoSearch(todos)
                .Taking(new RouteValue<Guid>("id"))
                .Responding(new Ok200(), new NotFound404())
        ),
        new Post("/todos",
            new TodoCreation(todos)
                .Taking(new JsonBody<NewTodo>())
                .Responding(new Created201(), new Unprocessable422())
        ),
        new Post("/todos/{id}/done",
            new TodoCompletion(todos)
                .Taking(new RouteValue<Guid>("id"))
                .Responding(new Ok200(), new NotFound404())
        )
    )
);
