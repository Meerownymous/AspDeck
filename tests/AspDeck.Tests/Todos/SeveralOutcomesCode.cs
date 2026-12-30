using Tonga;
using Tonga.Enumerable;
using Tonga.Text;

namespace AspDeck.Tests.Todos;

/// <summary>
/// C# code with one route for each number of outcomes from two to six, with the given answer for the first one.
/// </summary>
// The word "cases" in the given method is a placeholder for its outcomes.
public sealed class SeveralOutcomesCode(string values, string method, string firstAnswer) : TextEnvelope(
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
                                {firstAnswer},
                                {new Joined(", ", others.Split(", ").AsMapped(_ => "new Ok200()")).Str()}
                            )
                        """
                    )
            ).Str()
        })"
    )
);
