using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with zero to five numbers, each with a route that names a method that returns a Task with a text.
/// </summary>
public sealed class NamedMethodRoutes : TheoryData<string, IRoute>
{
    public NamedMethodRoutes()
    {
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(Shelf, new Ok200())
        );
        Add(
            "/shelf",
            new Get("/shelf")
                .Taking()
                .Responding(ShelfCancellable, new Ok200())
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(ShelfOf, new Ok200())
        );
        Add(
            "/shelf/1",
            new Get("/shelf/{first}")
                .Taking(new RouteValue<int>("first"))
                .Responding(ShelfOfCancellable, new Ok200())
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(ShelfOfTwo, new Ok200())
        );
        Add(
            "/shelf/1/2",
            new Get("/shelf/{first}/{second}")
                .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                .Responding(ShelfOfTwoCancellable, new Ok200())
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(ShelfOfThree, new Ok200())
        );
        Add(
            "/shelf/1/2/3",
            new Get("/shelf/{first}/{second}/{third}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third")
                ).Responding(ShelfOfThreeCancellable, new Ok200())
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding(ShelfOfFour, new Ok200())
        );
        Add(
            "/shelf/1/2/3/4",
            new Get("/shelf/{first}/{second}/{third}/{fourth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth")
                ).Responding(ShelfOfFourCancellable, new Ok200())
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding(ShelfOfFive, new Ok200())
        );
        Add(
            "/shelf/1/2/3/4/5",
            new Get("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                .Taking(
                    new RouteValue<int>("first"),
                    new RouteValue<int>("second"),
                    new RouteValue<int>("third"),
                    new RouteValue<int>("fourth"),
                    new RouteValue<int>("fifth")
                ).Responding(ShelfOfFiveCancellable, new Ok200())
        );

        static Task<string> Shelf() =>
            Task.FromResult("shelf");

        static Task<string> ShelfCancellable(CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? "shelf" : "no token");

        static Task<string> ShelfOf(int first) =>
            Task.FromResult($"shelf {first}");

        static Task<string> ShelfOfCancellable(int first, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first}" : "no token");

        static Task<string> ShelfOfTwo(int first, int second) =>
            Task.FromResult($"shelf {first} {second}");

        static Task<string> ShelfOfTwoCancellable(int first, int second, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token");

        static Task<string> ShelfOfThree(int first, int second, int third) =>
            Task.FromResult($"shelf {first} {second} {third}");

        static Task<string> ShelfOfThreeCancellable(int first, int second, int third, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token");

        static Task<string> ShelfOfFour(int first, int second, int third, int fourth) =>
            Task.FromResult($"shelf {first} {second} {third} {fourth}");

        static Task<string> ShelfOfFourCancellable(int first, int second, int third, int fourth, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth}" : "no token");

        static Task<string> ShelfOfFive(int first, int second, int third, int fourth, int fifth) =>
            Task.FromResult($"shelf {first} {second} {third} {fourth} {fifth}");

        static Task<string> ShelfOfFiveCancellable(int first, int second, int third, int fourth, int fifth, CancellationToken cancel) =>
            Task.FromResult(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth} {fifth}" : "no token");
    }
}
