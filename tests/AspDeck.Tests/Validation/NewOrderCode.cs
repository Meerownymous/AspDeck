using Tonga.Text;

namespace AspDeck.Tests.Validation;

/// <summary>
/// C# code of a route that answers "ran", with the given records.
/// </summary>
public sealed class NewOrderCode(string records, string routes) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Collections.Generic;
        using System.ComponentModel.DataAnnotations;
        using System.Linq;
        using System.Security.Claims;
        using System.Text.Json;
        using System.Text.Json.Nodes;
        using System.Text.Json.Serialization;
        using System.IO;
        using System.Threading;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Http;
        using AspDeck.Route;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Http;
        using Microsoft.AspNetCore.Mvc;
        using Microsoft.Extensions.DependencyInjection;

        {{records}}

        public sealed class ShopRoute() : RouteEnvelope(new JoinedRoute({{routes}}));
        """
    )
)
{
    /// <summary>
    /// Code that takes a NewOrder with a function and with a method.
    /// </summary>
    public NewOrderCode(string records) : this(
        records,
        """
        new Post("/function", (NewOrder body) => "ran"),
        new Post("/method").Taking(new JsonBody<NewOrder>()).Responding(_ => "ran", new Ok200())
        """
    )
    { }
}
