# An app adds roles at each request

## Decision

The roles of a person come from the login provider. An app may add a source of its own, and its roles count too. AspDeck
asks that source at each request on a route that needs a role. The roles of the provider come with the login and stay
until the next one.

## Why

We want a role an app takes away to be gone at the next click. An admin who leaves the team would otherwise keep their
rights until the login ends.

## Consequences

- A request on such a route costs one more read in the app.
- An app that finds the read too dear puts a cache around its source.
- An app with Google as provider needs a source of its own for roles, for Google sends none.

## Rejected

- The app's roles in the cookie: a role taken away would last for hours or days.
- The roles of the provider alone: an app could not give roles by itself.
