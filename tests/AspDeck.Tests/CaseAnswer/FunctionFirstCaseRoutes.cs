using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using OneOf;
using Xunit;

namespace AspDeck.Tests.CaseAnswer;

/// <summary>
/// Routes at /cases/{number} that answer the case with this number, the first one by a function.
/// </summary>
// The first case is 0 with status 201 and an address, the next one 1 with 231, and so on.
public sealed class FunctionFirstCaseRoutes : TheoryData<int, IRoute>
{
    public FunctionFirstCaseRoutes()
    {
        Add(
            2,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string>[] { 1, "two" }[number],
                    first => TypedResults.Created($"/cases/{first}", first),
                    new JsonCaseAnswer(231)
                )
        );
        Add(
            3,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string, bool>[] { 1, "two", true }[number],
                    first => TypedResults.Created($"/cases/{first}", first),
                    new JsonCaseAnswer(231),
                    new JsonCaseAnswer(232)
                )
        );
        Add(
            4,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string, bool, Guid>[] { 1, "two", true, Guid.Empty }[number],
                    first => TypedResults.Created($"/cases/{first}", first),
                    new JsonCaseAnswer(231),
                    new JsonCaseAnswer(232),
                    new JsonCaseAnswer(233)
                )
        );
        Add(
            5,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string, bool, Guid, double>[] { 1, "two", true, Guid.Empty, 5.5 }[number],
                    first => TypedResults.Created($"/cases/{first}", first),
                    new JsonCaseAnswer(231),
                    new JsonCaseAnswer(232),
                    new JsonCaseAnswer(233),
                    new JsonCaseAnswer(234)
                )
        );
        Add(
            6,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string, bool, Guid, double, char>[] { 1, "two", true, Guid.Empty, 5.5, '6' }[number],
                    first => TypedResults.Created($"/cases/{first}", first),
                    new JsonCaseAnswer(231),
                    new JsonCaseAnswer(232),
                    new JsonCaseAnswer(233),
                    new JsonCaseAnswer(234),
                    new JsonCaseAnswer(235)
                )
        );
    }
}
