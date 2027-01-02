using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code of a web app with the given parts, and some use cases and a memory to use.
/// </summary>
public sealed class AppCode(string parts) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Linq;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Feature;
        using AspDeck.Http;
        using AspDeck.Ingredient;
        using AspDeck.Route;
        using AspDeck.Setting;
        using Eluvion;
        using Eluvion.Craft;
        using Eluvion.Effect;
        using Eluvion.Seed;
        using Eluvion.UseCase;
        using Eluvion.Watch;
        using Microsoft.AspNetCore.Http;

        namespace Apia
        {
            public interface IMemory
            {
                Task<int> Count(string name);

                IMemory Recall();
            }
        }

        public sealed record Period(TimeSpan Span);

        public sealed class Doubled() : CraftEnvelope<int, int>(number => number * 2);

        public sealed class Doubling() : UseCaseEnvelope<int, int>(number =>
            number.Craft(new Doubled())
        );

        public sealed class Tidying() : UseCaseEnvelope<int>(start =>
            start.Craft(new AsCraft<ValueTuple, int>(_ => 1))
        );

        public sealed class Orders
        {
            public int Count(int days) => days;

            public int Count(ICraft<int, int> step) => 1;

            public Task<int> Found(int id) => Task.FromResult(id);
        }

        public static class Shop
        {
            public static WebApp App(
                ISettings settings,
                Orders orders,
                Apia.IMemory memory,
                TimeProvider clock,
                IBacklog<int> numbers,
                IUseCase<Period, int> counting,
                IUseCase<ValueTuple, int> tidying
            ) => new({{parts}});
        }
        """
    )
);
