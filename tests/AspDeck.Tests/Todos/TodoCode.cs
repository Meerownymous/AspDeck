using Tonga.Text;

namespace AspDeck.Tests.Todos;

/// <summary>
/// C# code that builds the given route with the todos of an app.
/// </summary>
public sealed class TodoCode(string route) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.CaseAnswer;
        using AspDeck.Http;
        using AspDeck.Route;
        using AspDeck.Tests.Todos;
        using Microsoft.AspNetCore.Http;
        using OneOf;

        public static class TodoApp
        {
            public static IRoute Route(ITodos todoRepo, ILogin todoLogin) => {{route}};
        }
        """
    )
);
