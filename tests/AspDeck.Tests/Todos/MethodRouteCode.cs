using Tonga.Text;

namespace AspDeck.Tests.Todos;

/// <summary>
/// C# code with a route that names the given method.
/// </summary>
// The method has the name Work.
public sealed class MethodRouteCode(string values, string method, string answers) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Threading;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Http;
        using AspDeck.Route;
        using Microsoft.AspNetCore.Http;
        using OneOf;

        public abstract class TodoApp
        {
            public abstract {{method}};

            public IRoute Route() =>
                new Delete("/todos")
                    .Taking({{values}})
                    .Responding(Work, {{answers}});
        }
        """
    )
);
