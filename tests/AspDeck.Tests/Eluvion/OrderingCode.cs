using Tonga.Text;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// C# code that builds the given answer with the orders of an app.
/// </summary>
public sealed class OrderingCode(string answer) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using AspDeck;
        using AspDeck.CaseAnswer;
        using AspDeck.Eluvion;
        using AspDeck.Http;
        using AspDeck.Route;
        using AspDeck.Tests.CaseAnswer;
        using AspDeck.Tests.Eluvion;
        using Eluvion.UseCase;
        using Microsoft.AspNetCore.Http;
        using OneOf;

        public static class OrderApp
        {
            public static IHttpAnswer Answer(IOrders orders) => {{answer}};
        }
        """
    )
);
