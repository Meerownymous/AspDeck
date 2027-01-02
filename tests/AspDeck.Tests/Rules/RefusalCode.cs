using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code of a shop with refusals of its own, that creates the given objects beside more declarations.
/// </summary>
public sealed class RefusalCode(string objects, string declarations, string refusal) : TextEnvelope(
    new AsText(
        $$"""
        #nullable enable annotations
        using System;
        using AspDeck;
        using System.Threading.Tasks;
        using AspDeck.Eluvion;
        using AspDeck.Feature;
        using AspDeck.Http;
        using AspDeck.Ingredient;
        using AspDeck.Route;
        using Eluvion;
        using Eluvion.Seed;
        using Eluvion.UseCase;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.Extensions.DependencyInjection;
        using OneOf;
        using Replycate;

        {{declarations}}

        public sealed record SoldOut(string Item) : IRefusal
        {
            public object Content() => Item;
        }

        public sealed record SoldOut<T>(T Item) : IRefusal
        {
            public object Content() => Item;
        }

        public static class Shop
        {
            public static object[] Objects(
                IUseCase<int, OneOf<string, NoSuch<int>>> search,
                IUseCase<int, OneOf<string, SoldOut>> ordering,
                IUseCase<int, OneOf<string, SoldOut<int>>> sale,
                IUseCase<int, OneOf<string, {{refusal}}>> closing
            ) =>
                new object[] { {{objects}} };

            private static Task<OneOf<string, SoldOut>> Found(int id) =>
                Task.FromResult<OneOf<string, SoldOut>>(new SoldOut("tea"));
        }
        """
    )
)
{
    /// <summary>
    /// Code with only the declarations of the shop.
    /// </summary>
    public RefusalCode(string objects) : this(objects, string.Empty)
    { }

    /// <summary>
    /// Code whose use case for closing returns a common refusal.
    /// </summary>
    public RefusalCode(string objects, string declarations) : this(objects, declarations, "NoSuch")
    { }
}
