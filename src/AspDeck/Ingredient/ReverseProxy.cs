using System.Net;
using Microsoft.AspNetCore.Builder;
using IPNetwork = System.Net.IPNetwork;

namespace AspDeck.Ingredient;

/// <summary>
/// Protocol, host and IP address of the visitor, taken from the headers of the given proxies.
/// </summary>
// You name a proxy by its IP address or its network, such as 10.0.0.4 or 10.0.0.0/24. Behind a chain of named proxies, the
// address in front of all of them counts. A host that isn't in the setting AllowedHosts is ignored. It throws during
// configuration if no proxy is named or a name can't be read, or if the app has another one or an UncheckedReverseProxy.
public sealed class ReverseProxy(params string[] proxies) : IngredientEnvelope(
    new ForwardedAddress(
        nameof(ReverseProxy),
        options =>
        {
            options.ForwardLimit = default;
            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();
            foreach (var network in NetworksOrThrow(proxies))
                options.KnownIPNetworks.Add(network);
        }
    )
)
{
    private const int BITS_PER_BYTE = 8;

    private static IPNetwork[] NetworksOrThrow(string[] proxies) =>
        proxies.Length > 0
            ? proxies
                .Select(NetworkOrThrow)
                .ToArray()
            : throw new InvalidOperationException(
                $"The {nameof(ReverseProxy)} names no proxy. It needs an IP address or a network."
            );

    private static IPNetwork NetworkOrThrow(string proxy) =>
        IPNetwork.TryParse(proxy, out var network)
            ? network
            : SingleAddress(
                AddressOrThrow(proxy)
            );

    private static IPNetwork SingleAddress(IPAddress address) =>
        new(
            address,
            address.GetAddressBytes().Length * BITS_PER_BYTE
        );

    private static IPAddress AddressOrThrow(string proxy) =>
        IPAddress.TryParse(proxy, out var address)
            ? address
            : throw new InvalidOperationException(
                $"The {nameof(ReverseProxy)} cannot read \"{proxy}\". "
                + "It needs an IP address such as 10.0.0.4, or a network such as 10.0.0.0/24."
            );
}
