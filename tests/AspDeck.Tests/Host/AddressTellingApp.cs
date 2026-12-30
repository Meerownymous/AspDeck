using System.Net;
using AspDeck.Host;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace AspDeck.Tests.Host;

/// <summary>
/// App that answers GET / with the protocol, host and IP address it sees, as if each request came from the given address.
/// </summary>
// If the given address is not a valid IP address, the sender has none, as with a Unix socket.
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
