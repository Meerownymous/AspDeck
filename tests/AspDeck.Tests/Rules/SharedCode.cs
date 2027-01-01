using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code of a project with ingredients and answers that several apps share.
/// </summary>
public sealed class SharedCode() : TextEnvelope(
    new AsText(
        """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Feature;
        using AspDeck.Http;
        using AspDeck.Ingredient;
        using Eluvion;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.Extensions.DependencyInjection;

        namespace Shared;

        public readonly struct Closed : IRefusal
        {
            public object Content() => "Closed";
        }

        public sealed class SharedAnswers() : IngredientEnvelope(
            new RefusalAnswers(new AnswerTo<Closed>(new Conflict409()))
        );

        public class OpenAnswers : IngredientEnvelope
        {
            public OpenAnswers() : base(new SharedAnswers()) { }
        }

        public sealed class Listed : IEnumerable<IIngredient>
        {
            public IEnumerator<IIngredient> GetEnumerator() { yield return new SharedAnswers(); }
            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        public static class Shelf
        {
            public static readonly IIngredient Field = new SharedAnswers();
            public static IIngredient Property => new SharedAnswers();
            public static RefusalAnswers Method() => new RefusalAnswers(Feature());
            public static IFeature<IServiceCollection> Feature() => new AnswerTo<Closed>(new Conflict409());
            public static T Any<T>() => (T)(object)new SharedAnswers();
            public static void Fill(IServiceCollection services) { }
            public static void Build(WebApplicationBuilder builder) { }
            public static WebApplicationBuilder Builder() => WebApplication.CreateBuilder();
            public static object Hidden => new SharedAnswers();
            public static int Count => 3;
        }
        """
    )
);
