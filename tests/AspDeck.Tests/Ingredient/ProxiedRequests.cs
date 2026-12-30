using System.Net;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Ingredient that changes each request as if it came through a proxy at 10.0.0.4.
/// </summary>
// The visitor has the address 203.0.113.7. The proxy turns HTTPS into HTTP and changes the host.
public sealed class ProxiedRequests() : IngredientEnvelope(
    new AsIngredient(
        Place.OnError,
        app => app.Use((context, next) =>
        {
            var request = context.Request;
            request.Headers["X-Forwarded-For"] = "203.0.113.7";
            request.Headers["X-Forwarded-Proto"] = request.Scheme;
            request.Headers["X-Forwarded-Host"] = $"{request.Host}";
            request.Scheme = "http";
            request.Host = new HostString("127.0.0.1", 5001);
            context.Connection.RemoteIpAddress = IPAddress.Parse("10.0.0.4");
            return next(context);
        })
    )
);
