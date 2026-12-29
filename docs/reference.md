# Reference

All classes an app is put together from, in tables.

## Ingredients

| Ingredient | What it gives an app |
| --- | --- |
| `Url` | an address to listen on, and an app may have several |
| `Routes` | routes, each a `Get`, `Post`, `Put`, `Patch`, `Delete`, an `OpenApiRoute`, or a `RouteGroup`, an `Open`, a `Closed` or an `Uncompressed` of them |
| `OpenApiDescription` | a description of the routes at `/openapi.json` in development, in `AspDeck.OpenApi` |
| `StaticFiles` | the files of `wwwroot`, open to everyone |
| `FallbackPage` | `index.html` for each path without a route, beside `StaticFiles` |
| `ResponseCompression` | compressed text and JSON for browsers that ask for it |
| `Https` | a redirect from HTTP to HTTPS, and browsers that stay there |
| `ReverseProxy` | protocol, host and IP address of the visitor, from the proxies it names |
| `UncheckedReverseProxy` | protocol and IP address of the visitor, from any sender |
| `ForwardedAddress` | protocol, host and IP address of the visitor, by options of ASP.NET, part of the two above |
| `Health` | 200 or 503 at `/health`, open to everyone |
| `Cycle` | work that repeats after a fixed pause, and an app may have several |
| `Roles` | roles of our own beside those of the login, asked at each request |
| `TestLogin` | one user with roles behind every request of a test, in `AspDeck.Testing` |
| `AllowedOrigins` | the websites whose pages may call the app |
| `WithoutCookies` | `AllowedOrigins` whose pages call without the cookie of a login |
| `RequestLimit` | 429 to a caller who sends more requests than the app allows |
| `AllowedRequests` | a rule of our own for the requests the app answers, in place of the built-in one |
| `OnError` | an answer to an exception, in place of the built-in 500 |
| `Log` | a log at the named targets, in place of those of ASP.NET |
| `FallbackOnError` | the built-in 500, also if an `OnError` fails |
| `RouteChoice` | an answer by `OnError` if the choice of a route fails, built in |
| `AccessCheck` | 401 without a login and 403 without access, inside the error handling, built in |
| `RequestCheck` | 403 to a change another website sends, with a login by cookie or Basic Auth, built in |
| `RequiredLog` | no start without a target that writes, built in |
| `Json` | other rules for JSON, on top of the built-in strict ones |
| `StrictJson` | 400 to JSON with a missing or unreadable value, built in |
| `RefusedValuesReport` | the names of those values in that 400, part of `StrictJson` |
| `OnePerPurposeIngredient` | an ingredient for a purpose only one can serve, such as the error handling |
| `JoinedIngredient` | several ingredients as one |
| `FeaturedIngredient` | an ingredient with further features, if it has a `FeatureOwner` |
| `AsIngredient` | an ingredient made of functions |

## Features

| Feature | Goes with | What it changes |
| --- | --- | --- |
| `Logging` | `OnError` | the level an exception is logged at |
| `NoLogging` | `OnError` | an answered exception stays out of the log |
| `GivenLogging` | `OnError` | a function of our own logs the exception |
| `ConsoleTarget` | `Log` | the console has the log |
| `AzureTarget` | `Log` | Azure App Service has the log |
| `ProviderTarget` | `Log` | an `ILoggerProvider` of .NET has the log |
| `NoCookies` | `AllowedOrigins` | pages of the named websites call without the cookie of a login |
| `RolesClaim` | `OpenIdLogin` | the claim that holds the roles, in `AspDeck.OpenId` |
| `JoinedFeature` | every ingredient with features | several features as one |

## Logins

| Login | How a caller gets in |
| --- | --- |
| `BasicAuthLogin` | with a client id and a secret |
| `OpenIdLogin` | at a provider with OpenID Connect, in `AspDeck.OpenId` |
| `RolesFromClaimLogin` | as with the `OpenIdLogin` inside, with roles from another claim |
| `MarkReadingLogin` | with an identity that has a `LoginMark`, for a login of our own |

A login of our own is an `ILogin`. `BasicAuthLogin` lives in `AspDeck.Login`, beside a `LoginEnvelope` that makes a login of
functions.

## Login keys

| Login keys | Where they are |
| --- | --- |
| `FolderLoginKeys` | in the files of a folder, without encryption |

Login keys of our own are an `ILoginKeys`. A `LoginDataProtectionProvider` locks the cookies of a login of our own with them.

## Accesses

| Access | Whom it lets in |
| --- | --- |
| `EveryoneAccess` | everyone, with or without a login |
| `RoleAccess` | each user with at least one of the roles it names |

## Health checks

| Health check | What it tells |
| --- | --- |
| `AsHealthCheck` | what a function tells |

A check of our own is an `IHealthCheck` of `AspDeck`. The checks that an app adds by `AddHealthChecks` of ASP.NET count too, and
`Degraded` of ASP.NET gets 200.

## Request rules

| Request rule | Which requests it allows |
| --- | --- |
| `SameOriginRule` | all but a change that a browser sends for another website |
| `OriginAllowingRule` | those of the websites it names, and those another rule allows |
| `LoginlessRequestAllowingRule` | those of the websites it names to which a browser added no login, and those another rule allows |
| `AsRequestRule` | those a function allows |

## Settings

| Settings | Where the values come from |
| --- | --- |
| `AppSettings` | environment variables, user secrets and the `appsettings` files |
| `ConfigurationSettings` | an `IConfiguration` of .NET |
| `GivenSettings` | names and values in the code |
| `SectionSettings` | other settings, below one name |
| `NonEmptySettings` | other settings, without an empty text |
