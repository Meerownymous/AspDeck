using Tonga;
using Tonga.Enumerable;
using Tonga.Text;

namespace AspDeck.Tests.Todos;

/// <summary>
/// C# code with a route for two to six outcomes each, the first one answered by a function.
/// </summary>
// The word "cases" in the given method stands for its outcomes.
public sealed class FunctionFirstCode(string values, string method) : TextEnvelope(
    new TodoCode(
        $"new JoinedRoute({
            new Joined(
                ", ",
                new[] { "int", "int, bool", "int, bool, long", "int, bool, long, char", "int, bool, long, char, byte" }
                    .AsMapped(others =>
                        $"""
                        new Get("/todos")
                            .Taking({values})
                            .Responding(
                                {method.Replace("cases", $"default(OneOf<Todo, {others}>)")},
                                todo => TypedResults.Ok(todo.Title),
                                {new Joined(", ", others.Split(", ").AsMapped(_ => "new Ok200()")).Str()}
                            )
                        """
                    )
            ).Str()
        })"
    )
);
