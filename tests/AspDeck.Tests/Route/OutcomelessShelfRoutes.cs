using System.Collections.Concurrent;
using AspDeck.Http;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Paths below /shelf with zero to five numbers, each with a route for one way to write a method that returns nothing.
/// </summary>
// Each method notes its path when it runs.
public sealed class OutcomelessShelfRoutes : TheoryData<string, Func<ConcurrentQueue<string>, IRoute>>
{
    public OutcomelessShelfRoutes()
    {
        Add(
            "/shelf",
            notes =>
                new Delete("/shelf")
                    .Taking()
                    .Responding(
                        () => notes.Enqueue("shelf"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf",
            notes =>
                new Delete("/shelf")
                    .Taking()
                    .Responding(
                        () => Task.Run(() => notes.Enqueue("shelf")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf",
            notes =>
                new Delete("/shelf")
                    .Taking()
                    .Responding(
                        cancel => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? "shelf" : "no token")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1",
            notes =>
                new Delete("/shelf/{first}")
                    .Taking(new RouteValue<int>("first"))
                    .Responding(
                        first => notes.Enqueue($"shelf {first}"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1",
            notes =>
                new Delete("/shelf/{first}")
                    .Taking(new RouteValue<int>("first"))
                    .Responding(
                        first => Task.Run(() => notes.Enqueue($"shelf {first}")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1",
            notes =>
                new Delete("/shelf/{first}")
                    .Taking(new RouteValue<int>("first"))
                    .Responding(
                        (first, cancel) => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? $"shelf {first}" : "no token")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2",
            notes =>
                new Delete("/shelf/{first}/{second}")
                    .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                    .Responding(
                        (first, second) => notes.Enqueue($"shelf {first} {second}"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2",
            notes =>
                new Delete("/shelf/{first}/{second}")
                    .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                    .Responding(
                        (first, second) => Task.Run(() => notes.Enqueue($"shelf {first} {second}")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2",
            notes =>
                new Delete("/shelf/{first}/{second}")
                    .Taking(new RouteValue<int>("first"), new RouteValue<int>("second"))
                    .Responding(
                        (first, second, cancel) => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? $"shelf {first} {second}" : "no token")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third")
                    ).Responding(
                        (first, second, third) => notes.Enqueue($"shelf {first} {second} {third}"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third")
                    ).Responding(
                        (first, second, third) => Task.Run(() => notes.Enqueue($"shelf {first} {second} {third}")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third")
                    ).Responding(
                        (first, second, third, cancel) => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? $"shelf {first} {second} {third}" : "no token")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth")
                    ).Responding(
                        (first, second, third, fourth) => notes.Enqueue($"shelf {first} {second} {third} {fourth}"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth")
                    ).Responding(
                        (first, second, third, fourth) => Task.Run(() => notes.Enqueue($"shelf {first} {second} {third} {fourth}")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth")
                    ).Responding(
                        (first, second, third, fourth, cancel) => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth}" : "no token")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4/5",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth"),
                        new RouteValue<int>("fifth")
                    ).Responding(
                        (first, second, third, fourth, fifth) => notes.Enqueue($"shelf {first} {second} {third} {fourth} {fifth}"),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4/5",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth"),
                        new RouteValue<int>("fifth")
                    ).Responding(
                        (first, second, third, fourth, fifth) => Task.Run(() => notes.Enqueue($"shelf {first} {second} {third} {fourth} {fifth}")),
                        new NoContent204()
                    )
        );
        Add(
            "/shelf/1/2/3/4/5",
            notes =>
                new Delete("/shelf/{first}/{second}/{third}/{fourth}/{fifth}")
                    .Taking(
                        new RouteValue<int>("first"),
                        new RouteValue<int>("second"),
                        new RouteValue<int>("third"),
                        new RouteValue<int>("fourth"),
                        new RouteValue<int>("fifth")
                    ).Responding(
                        (first, second, third, fourth, fifth, cancel) => Task.Run(() => notes.Enqueue(cancel.CanBeCanceled ? $"shelf {first} {second} {third} {fourth} {fifth}" : "no token")),
                        new NoContent204()
                    )
        );
    }
}
