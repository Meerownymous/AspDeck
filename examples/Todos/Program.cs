using AspDeck;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using Todos;
using Todos.UseCases;

var todos = new RamTodos();

await new WebApp(
    new Url("http://localhost:5001"),
    new Routes(
        new Get("/todos", () => todos.All()),
        new Get("/todos/{id}",
            new TodoSearch(todos)
                .Taking(new RouteValue<Guid>("id"))
        ),
        new Post("/todos",
            new TodoCreation(todos)
                .Taking(new JsonBody<NewTodo>())
        ),
        new Post("/todos/{id}/done",
            new TodoCompletion(todos)
                .Taking(new RouteValue<Guid>("id"))
        )
    )
).RunAsync();
