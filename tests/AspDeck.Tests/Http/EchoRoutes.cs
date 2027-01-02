using AspDeck.Http;
using AspDeck.Route;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that send back a value from their path, once with a function and once with a method.
/// </summary>
public sealed class EchoRoutes() : RouteEnvelope(
    new JoinedRoute(
        new RouteGroup("/function",
            new Get("/id/{id}", (Guid id) => Results.Json(id)),
            new Get("/count/{count}", (int count) => Results.Json(count)),
            new Get("/price/{price}", (decimal price) => Results.Json(price)),
            new Get("/day/{day}", (DateOnly day) => Results.Json(day)),
            new Get("/time/{time}", (DateTime time) => Results.Json(time)),
            new Get("/moment/{moment}", (DateTimeOffset moment) => Results.Json(moment)),
            new Get("/size/{size}", (CupSize size) => Results.Json(size)),
            new Get("/name/{name?}", (string name) => Results.Json(name))
        ),
        new RouteGroup("/method",
            new Get("/id/{id}")
                .Taking(new RouteValue<Guid>("id"))
                .Responding(id => id, new Ok200()),
            new Get("/count/{count}")
                .Taking(new RouteValue<int>("count"))
                .Responding(count => count, new Ok200()),
            new Get("/price/{price}")
                .Taking(new RouteValue<decimal>("price"))
                .Responding(price => price, new Ok200()),
            new Get("/day/{day}")
                .Taking(new RouteValue<DateOnly>("day"))
                .Responding(day => day, new Ok200()),
            new Get("/time/{time}")
                .Taking(new RouteValue<DateTime>("time"))
                .Responding(time => time, new Ok200()),
            new Get("/moment/{moment}")
                .Taking(new RouteValue<DateTimeOffset>("moment"))
                .Responding(moment => moment, new Ok200()),
            new Get("/size/{size}")
                .Taking(new RouteEnum<CupSize>("size"))
                .Responding(size => size, new Ok200()),
            new Get("/name/{name?}")
                .Taking(new RouteValue<string>("name"))
                .Responding(name => name, new Ok200())
        )
    )
);
