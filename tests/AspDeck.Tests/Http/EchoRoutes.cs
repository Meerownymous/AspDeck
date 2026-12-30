using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Route;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Http;

/// <summary>
/// Routes that send back a value of their path, once by a function and once by a method.
/// </summary>
public sealed class EchoRoutes() : RouteEnvelope(
    new JoinedRoute(
        new Get("/function/id/{id}", (Guid id) => Results.Json(id)),
        new Get("/method/id/{id}")
            .Taking(new RouteValue<Guid>("id"))
            .Responding(id => id, new Ok()),
        new Get("/function/count/{count}", (int count) => Results.Json(count)),
        new Get("/method/count/{count}")
            .Taking(new RouteValue<int>("count"))
            .Responding(count => count, new Ok()),
        new Get("/function/price/{price}", (decimal price) => Results.Json(price)),
        new Get("/method/price/{price}")
            .Taking(new RouteValue<decimal>("price"))
            .Responding(price => price, new Ok()),
        new Get("/function/day/{day}", (DateOnly day) => Results.Json(day)),
        new Get("/method/day/{day}")
            .Taking(new RouteValue<DateOnly>("day"))
            .Responding(day => day, new Ok()),
        new Get("/function/time/{time}", (DateTime time) => Results.Json(time)),
        new Get("/method/time/{time}")
            .Taking(new RouteValue<DateTime>("time"))
            .Responding(time => time, new Ok()),
        new Get("/function/moment/{moment}", (DateTimeOffset moment) => Results.Json(moment)),
        new Get("/method/moment/{moment}")
            .Taking(new RouteValue<DateTimeOffset>("moment"))
            .Responding(moment => moment, new Ok()),
        new Get("/function/name/{name?}", (string name) => Results.Json(name)),
        new Get("/method/name/{name?}")
            .Taking(new RouteValue<string>("name"))
            .Responding(name => name, new Ok())
    )
);
