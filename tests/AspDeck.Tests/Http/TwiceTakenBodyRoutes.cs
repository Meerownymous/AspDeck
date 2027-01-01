using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that take a Base64 body and another value of the same body.
/// </summary>
public sealed class TwiceTakenBodyRoutes : TheoryData<IRoute>
{
    public TwiceTakenBodyRoutes()
    {
        Add(
            new Post("/notes")
                .Taking(new Base64Body(), new Base64Body())
                .Responding((_, note) => note, new Ok200())
        );
        Add(
            new Post("/notes")
                .Taking(new Base64Body(), new JsonBody<NewTodo>())
                .Responding((_, todo) => todo, new Ok200())
        );
        Add(
            new Post("/notes")
                .Taking(new JsonBody<NewTodo>(), new Base64Body())
                .Responding((_, note) => note, new Ok200())
        );
    }
}
