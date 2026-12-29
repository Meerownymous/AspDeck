using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using OneOf;
using Xunit;

namespace AspDeck.Tests.CaseAnswer;

/// <summary>
/// Routes at /cases/{number} that answer the case with this number, each with its count of cases.
/// </summary>
// The first case is 0 with status 230, the next one 1 with 231, and so on.
public sealed class CaseRoutes : TheoryData<int, IRoute>
{
    public CaseRoutes()
    {
        Add(
            1,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(_ => 1, new JsonCaseAnswer(230))
        );
        Add(
            2,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string>[] { 1, "two" }[number],
                    new JsonCaseAnswer(230),
                    new JsonCaseAnswer(231)
                )
        );
        Add(
            3,
            new Get("/cases/{number}")
                .Taking(new RouteValue<int>("number"))
                .Responding(
                    number => new OneOf<int, string, bool>[] { 1, "two", true }[number],
                    new JsonCaseAnswer(230),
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
                    new JsonCaseAnswer(230),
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
                    new JsonCaseAnswer(230),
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
                    new JsonCaseAnswer(230),
                    new JsonCaseAnswer(231),
                    new JsonCaseAnswer(232),
                    new JsonCaseAnswer(233),
                    new JsonCaseAnswer(234),
                    new JsonCaseAnswer(235)
                )
        );
    }
}
