using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code that builds a route, with some route classes of an app to use.
/// </summary>
public sealed class TeaRouteCode(string route) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using AspDeck;
        using AspDeck.Route;

        public static class Names
        {
            public const string TEAS = "/teas";
        }

        public sealed class TeaRoutes() : RouteEnvelope(
            new JoinedRoute(
                new Get("/teas", () => 1)
            )
        );

        public sealed class LoopingRoutes() : RouteEnvelope(
            new JoinedRoute(new LoopingRoutes())
        );

        public sealed class PathRoute(string path) : RouteEnvelope(
            new Get(path, () => 1)
        );

        public sealed class UnknownRoute() : RouteEnvelope(
            _ => { }
        );

        public static class Shop
        {
            public static IRoute Route(ILogin login, string unknown) => {{route}};
        }
        """
    )
);
