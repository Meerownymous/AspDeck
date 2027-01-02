using System.ComponentModel.DataAnnotations;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that send back a value from their query, once with a function and once with a method.
/// </summary>
public sealed class QueryEchoRoutes() : RouteEnvelope(
    new JoinedRoute(
        new RouteGroup("/function",
            new Get("/count", ([FromQuery] int count) => Results.Json(count)),
            new Get("/page", ([FromQuery] int page = 1) => Results.Json(page)),
            new Get("/name", ([FromQuery] string name = "Tea") => Results.Json(name)),
            new Get("/days", ([FromQuery, Range(1, 36_500)] int days = 7) => Results.Json(days)),
            new Get("/shelf/{shelf}", ([Range(1, 9)] int shelf) => Results.Json(shelf))
        ),
        new RouteGroup("/method",
            new Get("/count")
                .Taking(new QueryValue<int>("count"))
                .Responding(count => count, new Ok200()),
            new Get("/page")
                .Taking(new QueryValue<int>("page", 1))
                .Responding(page => page, new Ok200()),
            new Get("/name")
                .Taking(new QueryValue<string>("name", "Tea"))
                .Responding(name => name, new Ok200()),
            new Get("/days")
                .Taking(
                    new QueryValue<int>("days", 7)
                        .Ranged(1, 36_500)
                ).Responding(days => days, new Ok200()),
            new Get("/shelf/{shelf}")
                .Taking(
                    new RouteValue<int>("shelf")
                        .Ranged(1, 9)
                ).Responding(shelf => shelf, new Ok200()),
            new Get("/shelves")
                .Taking(
                    new QueryValue<int>("from")
                        .Ranged(1, 9),
                    new QueryValue<int>("to", 9)
                        .Ranged(1, 9)
                ).Responding((from, to) => from + to, new Ok200())
        )
    )
);
