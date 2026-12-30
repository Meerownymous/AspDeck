using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code that builds the given route, beside records of a shop.
/// </summary>
public sealed class RouteCode(string route) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Http;
        using AspDeck.Route;
        using Eluvion;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        using OneOf;

        public sealed record NewOrder(string Item);

        public readonly record struct Quantity(int Pieces);

        public sealed record OrderNumber(string Digits)
        {
            public static bool TryParse(string text, out OrderNumber number)
            {
                number = new OrderNumber(text);
                return true;
            }
        }

        public sealed record Page(int Number)
        {
            public static ValueTask<Page> BindAsync(HttpContext context) => new(new Page(1));
        }

        public static class Orders
        {
            public static string Item(NewOrder order) => order.Item;

            public static string Change(Guid id, NewOrder order) => order.Item;
        }

        public static class Shop
        {
            public static IRoute Route(IUseCase<NewOrder, OneOf<string, int>> ordering) => {{route}};
        }
        """
    )
);
