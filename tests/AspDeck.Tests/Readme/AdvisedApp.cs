using Tonga.Text;

namespace AspDeck.Tests.Readme;

/// <summary>
/// C# code of an app with the given part, and the use cases and the login of the template.
/// </summary>
public sealed class AdvisedApp(string part) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Http;
        using AspDeck.Ingredient;
        using AspDeck.OpenId;
        using AspDeck.Route;
        using AspDeck.Setting;
        using Eluvion;
        using Eluvion.Seed;
        using Eluvion.UseCase;
        using OneOf;
        using Replycate;

        public sealed record Order(Guid Id, string Item);

        public sealed record Period(TimeSpan Span);

        public sealed record Age(int Days);

        public sealed class Orders;

        public sealed class OrderSearch(Orders orders) : UseCaseEnvelope<Guid, OneOf<Order, NoSuch>>(wish =>
            wish.Craft(id => (OneOf<Order, NoSuch>)new Order(id, $"{orders}"))
        );

        public sealed class OrdersByPeriod(Orders orders) : UseCaseEnvelope<Period, Order[]>(wish =>
            wish.Craft(period => new[] { new Order(Guid.Empty, $"{orders}{period}") })
        );

        public sealed class OrderDeletion(Orders orders) : UseCaseEnvelope<Age, Done>(wish =>
            wish.Craft(_ => new Done())
        );

        public sealed class OrderMailing(Orders orders) : UseCaseEnvelope<Guid, OneOf<Done, Unavailable>>(wish =>
            wish.Craft(_ => (OneOf<Done, Unavailable>)new Done())
        );

        public static class Shop
        {
            public static WebApp App(
                ISettings settings,
                OpenIdLogin login,
                Orders orders,
                IBacklog<Order> newOrders
            ) => new({{part}});
        }
        """
    )
);
