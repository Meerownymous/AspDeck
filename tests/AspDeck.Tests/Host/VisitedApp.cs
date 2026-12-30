using System.Net;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that reads the IP address of a visitor from the header Visitor.
/// </summary>
// Without the header, the sender has no address, as with a Unix socket.
public sealed class VisitedApp(params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            new JoinedIngredient(ingredients),
            new AsIngredient(Place.OnError, app => app.Use((request, next) =>
            {
                if (IPAddress.TryParse($"{request.Request.Headers["Visitor"]}", out var address))
                    request.Connection.RemoteIpAddress = address;
                return next(request);
            }))
        )
);
