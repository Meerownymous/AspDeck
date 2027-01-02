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
            new Get("/", new AllTodos(todos)),
            new Get("/{id}",
                new TodoSearch(todos)
                    .Taking(new RouteValue<Guid>("id"))
            ),
            new Post("/",
                new TodoCreation(todos)
                    .Taking(new JsonBody<TodoCreation.Wish>())
            ),
            new Post("/{id}/done",
                new TodoCompletion(todos)
                    .Taking(new RouteValue<Guid>("id"))
            )
        )
    )
).RunAsync();
