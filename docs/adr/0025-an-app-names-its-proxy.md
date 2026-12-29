# An app names its proxy

## Decision

`ReverseProxy` takes protocol, host and IP address of the visitor from the `X-Forwarded` headers of the proxies it names,
by address or by network:

```csharp
new ReverseProxy("10.0.0.4", "10.0.1.0/24")
```

It acts at the place `ReverseProxy`, behind the error handling and ahead of `Https`. Every other sender is ignored.
In a chain, the last address without a name is the visitor.

`UncheckedReverseProxy` believes the last entry of any sender and leaves the host alone. It is for a proxy with an
unknown address, as on Azure.

## Why

We want a login at a provider to come back over HTTPS.

We do not want a visitor to pass as someone else by writing a header.

## Consequences

- Without a readable name the app does not start.
- A sender at a Unix socket has no address and is ignored.
- A forwarded host outside the setting `AllowedHosts` is ignored. ASP.NET checks `Host` first, so it needs that name too.
- A visitor inside a named network can forge an address.
- A proxy sets all three headers. A visitor could write the one it leaves out.
- `ASPNETCORE_FORWARDEDHEADERS_ENABLED` believes every sender. Both switch it off, and
  [warn](0039-a-start-tells-what-looks-wrong.md).

## Rejected

- `localhost` as a standard name: the app never named it.
- No start with the variable of ASP.NET: a hosting service may set it for us.
- The forwarded host from any sender: a proxy may pass on what a visitor writes there.
- A text such as `*` for any sender: it hides the danger.
