using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code that builds a route, beside the given records and those of a shop.
/// </summary>
public sealed class RouteCode(string route, string records) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Collections.Generic;
        using System.ComponentModel.DataAnnotations;
        using System.Text.Json.Serialization;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Http;
        using AspDeck.Route;
        using Eluvion;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.Extensions.Validation;
        using OneOf;

        {{records}}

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
)
{
    /// <summary>
    /// Code with the records of the shop alone.
    /// </summary>
    public RouteCode(string route) : this(route, string.Empty)
    { }
}
