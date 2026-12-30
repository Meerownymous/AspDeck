using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Paths below /shelf with two to five numbers, each with a route whose use case takes all of them as one text.
/// </summary>
public sealed class JoinedWishRoutes : TheoryData<string, IRoute>
{
    public JoinedWishRoutes()
    {
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}",
                new WishNoting<string>([])
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        (first, second) => $"shelf {first} {second}"
                    ).Responding(new Ok200(), new NotFound404())
            )
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}",
                new WishNoting<string>([])
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        (first, second, third) => $"shelf {first} {second} {third}"
                    ).Responding(new Ok200(), new NotFound404())
            )
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}",
                new WishNoting<string>([])
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth"),
                        (first, second, third, fourth) => $"shelf {first} {second} {third} {fourth}"
                    ).Responding(new Ok200(), new NotFound404())
            )
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}",
                new WishNoting<string>([])
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth"),
                        new RouteValue<int>("fifth"),
                        (first, second, third, fourth, fifth) => $"shelf {first} {second} {third} {fourth} {fifth}"
                    ).Responding(new Ok200(), new NotFound404())
            )
        );
    }
}
