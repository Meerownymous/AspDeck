# An app names its proxy

## Decision

`ReverseProxy` reads the protocol, host and IP address of the visitor from the `X-Forwarded` headers. It only believes
the proxies you name, by address or by network:

```csharp
new ReverseProxy("10.0.0.4", "10.0.1.0/24")
```

It runs at the place `ReverseProxy`, after the error handling and before `Https`. It ignores every other sender. In a
chain, the last address you didn't name is the visitor.

`UncheckedReverseProxy` believes the last entry of any sender and doesn't change the host. Use it if you don't know the
proxy's address, as on Azure.

## Why

Without these headers, a login at a provider would come back over HTTP.

If the app believed everyone, a visitor could fake an address.

## Consequences

- If you name no proxy, or one the app can't read, it doesn't start.
- A sender at a Unix socket has no address and is ignored.
- A forwarded host outside the setting `AllowedHosts` is ignored. ASP.NET checks `Host` first, so it needs that name
  too.
- A visitor inside a named network can fake an address.
- A proxy must set all three headers. A visitor could write the one it leaves out.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` believes every sender. Both switch it off and
  [warn](../production.md#dont-start-with-a-warning).

## Rejected

- `localhost` as a default: the app never named it.
- No start with the variable of ASP.NET: a hosting service may set it.
- The forwarded host from any sender: a proxy may pass on what a visitor writes there.
- A text such as `*` for any sender: it hides the danger.
