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
        new RouteGroup("/todos",
            new Get("/", () => todos.All()),
            new Get("/{id}",
                new TodoSearch(todos)
                    .Taking(new RouteValue<Guid>("id"))
                    .Responding(new Ok200())
            ),
            new Post("/",
                new TodoCreation(todos)
                    .Taking(new JsonBody<NewTodo>())
                    .Responding(new Created201())
            ),
            new Post("/{id}/done",
                new TodoCompletion(todos)
                    .Taking(new RouteValue<Guid>("id"))
                    .Responding(new Ok200())
            )
        )
    )
).RunAsync();
