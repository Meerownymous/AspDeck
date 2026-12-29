using System.Net;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that answers GET / with the protocol, host and IP address it sees, each request sent from the given address.
/// </summary>
// Without a text as address, the sender has none, as at a Unix socket.
public sealed class AddressTellingApp(string senderAddress, params IIngredient[] ingredients) : HostEnvelope(
    () =>
        new TestedApp(
            new JoinedIngredient(ingredients),
            new Routes(
                new Get("/", (HttpRequest request) =>
                    $"{request.Scheme}://{request.Host} {request.HttpContext.Connection.RemoteIpAddress}"
                )
            ),
            new AsIngredient(Place.OnError, app => app.Use((request, next) =>
            {
                if (IPAddress.TryParse(senderAddress, out var address))
                    request.Connection.RemoteIpAddress = address;
                return next(request);
            }))
        )
);
