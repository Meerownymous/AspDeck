# Reference

All classes an app is put together from, in tables.

## Ingredients

| Ingredient | What it gives an app |
| --- | --- |
| `Url` | an address to listen on, and an app may have several |
| `Routes` | routes, each a `Get`, `Post`, `Put`, `Patch`, `Delete`, an `OpenApiRoute`, or a `RouteGroup`, an `Open`, a `Closed`, a `Limited`, an `Uncompressed`, a `Described` or an `Intercepted` of them |
| `OpenApiDescription` | a description of the routes at `/openapi.json` in development, with closed ones by `.WithClosed()`, in `AspDeck.OpenApi` |
| `StaticFiles` | the files of `wwwroot`, open to everyone. A browser asks for each one again |
| `FallbackPage` | `index.html` for each path without a route, beside `StaticFiles` |
| `ResponseCompression` | compressed text and JSON over HTTP for browsers that ask for it, and over HTTPS by `.AlsoOverHttps()` |
| `Https` | a redirect from HTTP to HTTPS, and browsers that stay there |
| `ReverseProxy` | protocol, host and IP address of the visitor, from the proxies it names |
| `UncheckedReverseProxy` | protocol and IP address of the visitor, from any sender |
| `ForwardedAddress` | protocol, host and IP address of the visitor, by options of ASP.NET, part of the two above |
| `Health` | 200 or 503 at `/health` or a path of ours, open to everyone. An app may have several |
| `Cycle` | work that repeats after a fixed pause, and an app may have several |
| `Jobs` | each waiting job of one kind done, also after a restart. The app keeps them in an `IBacklog` |
| `TurnTakingWork` | work that repeats, on one server at a time if it has turns, part of both |
| `VerifiedPause` | no start with a pause below a millisecond or above 49 days, part of both |
| `Roles` | roles of our own beside those of the login, asked at each request |
| `TestLogin` | one user with roles behind every request of a test, in `AspDeck.Testing` |
| `AllowedOrigins` | the websites whose pages may call the app |
| `RequestLimit` | 429 to a caller who sends more requests than the app allows |
| `AllowedRequests` | requests of other websites that pass the `RequestCheck` too, named by a function |
| `OnError` | an answer to an exception, in place of the built-in 500 |
| `Log` | a log at the named targets, in place of those of ASP.NET |
| `RedactedLog` | a log without the path, query, user and IP address of a request, and with the named fields of a value |
| `LogRedaction` | the work of a `RedactedLog` ahead of every target, built in |
| `FallbackOnError` | the built-in 500, also if an `OnError` fails |
| `RouteChoice` | an answer by `OnError` if the choice of a route fails, built in |
| `RouteMap` | the routes of `Routes`, handed to ASP.NET ahead of every other ingredient at `Place.Routes`, built in |
| `RouteCheck` | no start with a route that ASP.NET cannot build, or with a second one at the path of a login, built in |
| `LimitCheck` | 429 to a caller beyond a `RequestLimit` or a `Limited`, built in |
| `VerifiedLimit` | no start with a limit without a number, part of both |
| `AccessCheck` | 401 without a login and 403 without access, inside the error handling, built in |
| `RequestCheck` | 403 to a change another website sends, with a login by cookie or Basic Auth or an `AllowedRequests`, built in |
| `StopAtWarnings` | no start if there is a `StartWarning` |
| `StartWarning` | a warning in the log as the app starts, if a function finds a reason |
| `StartWarningsReport` | the log of each `StartWarning`, or no start beside a `StopAtWarnings`, built in |
| `RequiredLog` | no start without a target that writes, built in |
| `Json` | other rules for JSON, on top of the built-in strict ones |
| `StrictJson` | 400 to JSON with a missing or unreadable value, built in |
| `ParameterValidation` | 400 to a value that breaks a [rule](routes.md#rules-for-a-value) such as `[Range]`, built in |
| `RefusedValuesReport` | the names of those values in that 400, part of `StrictJson` |
| `OnePerPurposeIngredient` | an ingredient for a purpose only one can serve, such as the error handling |
| `JoinedIngredient` | several ingredients as one |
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
| `ShownFields` | `RedactedLog` | the fields that the log has of a value, also by `.Showing<T>(…)` |
| `NoCookies` | `AllowedOrigins` | pages of the named websites call without the cookie of a login, also by `.WithoutCookies()` |
| `CachedFiles` | `StaticFiles` | a browser keeps the files below a path, also by `.Cached(…)` |
| `RevalidatedFiles` | `StaticFiles` | a browser asks for each file again, built in |
| `ExceptedPath` | `FallbackPage` | an unknown path below the named one gets 404 or a result of ours, also by `.Except(…)` |
| `HttpsCompression` | `ResponseCompression` | answers over HTTPS are compressed too, also by `.AlsoOverHttps()` |
| `HealthCheckTimeout` | `Health` | how long a check may take, also by `.Within(…)` |
| `FirstRunTime` | `Cycle` | the first run waits for a time of day, also by `.FirstRunAt(…)` |
| `FirstRunDelay` | `Cycle` | the first run waits for a span of time, also by `.FirstRunAfter(…)` |
| `TurnTaking` | `Cycle`, `Jobs` | the work runs on one server at a time, by turns the app keeps, also behind the work in the constructor or by `.WithTurns(…)` |
| `Parallelism` | `Jobs` | how many jobs run at once, in no fixed order, also by `.AtOnce(…)` |
| `Retries` | `Jobs` | how often a failed job is tried and after which pauses, also by `.WithRetries(…)` |
| `AddressLimitBypass` | `RequestLimit` | users with a login pass even if their IP address has used up its limit, also by `.UsersBypassAddressLimit()` |
| `HstsMaxAge` | `Https` | how long a browser stays with HTTPS, also by `.For(…)` |
| `Subdomains` | `Https` | a browser stays with HTTPS on each subdomain too, also by `.WithSubdomains()` |
| `RolesClaim` | `OpenIdLogin` | the claim that holds the roles, also by `.RolesFrom(…)`, in `AspDeck.OpenId` |
| `JoinedFeature` | every ingredient with features | several features as one |

`ProblemCopyingResult`, `FileHiddenRoutes` and `NormalizedPaths` are parts of `StaticFiles` and `FallbackPage`.

## Storages for tests

| Storage | What it keeps in memory |
| --- | --- |
| `RamTurns` | the turns of a `Cycle` or of `Jobs`, as an `ITurns` |
| `RamBacklog` | the jobs we name, or those of a queue of ours, as an `IBacklog` |

They live in `AspDeck.Testing`, beside `JumpingClock`, a `TimeProvider` that jumps to the end of each wait. The page about
tests shows [a job](tests.md#test-a-job), [a turn](tests.md#test-work-that-several-servers-share) and
[the clock](tests.md#test-a-failed-job).

## Pauses between tries

| Pauses | How often a failed job is tried |
| --- | --- |
| `GrowingPauses` | 14 times or as we say, each pause twice as long as the one before |
| `EndlessTries` | without end, by the pauses of another list and then by its last one |
| `SingleTry` | once |

They are an `IEnumerable<TimeSpan>` of .NET, so a list of our own fits too.

## Answers of a route

| Answer | What a route sends |
| --- | --- |
| `AsHttpAnswer` | the result of a function |
| `RespondingHttpAnswer` | an answer for each of one to six outcomes |
| `RespondingResultHttpAnswer` | a result of ASP.NET for each of one to six outcomes |
| `RespondingMixedHttpAnswer` | a result of ASP.NET for the first of two to six outcomes, and an answer for each other one |
| `OutcomelessHttpAnswer` | an answer without a body, once a method that returns nothing is done |
| `OutcomeHttpAnswer` | a result that a function makes of an outcome |
| `StatusListingHttpAnswer` | a result that a function makes of an outcome, each fixed status listed |
| `MissingHttpAnswer` | nothing, for it stops the start with a text |

An answer of our own is an `IHttpAnswer`, and an `HttpAnswerEnvelope` makes one of functions or of another answer.
A class without a package here lives in `AspDeck.Http`. A `Get` takes a list directly too.

## Values of a request

| Value | What a route takes |
| --- | --- |
| `JsonBody` | the JSON body as a record, checked by the [rules of the record](routes.md#rules-for-a-value) |
| `RouteValue` | the value at a placeholder of the path |
| `RouteEnum` | the value of an [enum](routes.md#an-enum-in-the-path), named at a placeholder of the path |
| `TextMappingRouteValue` | the value at a placeholder of the path, read from what a function makes of its text |
| `LoggedInUser` | the `User` who sent the request |
| `ParameterRequestValue` | what ASP.NET reads for the parameter of a function, such as a value of the query |
| `JoinedRequestValue` | two to five values as one |
| `EmptyRequestValue` | nothing |
| `TakingUseCase` | the outcome of a use case, in `AspDeck.Eluvion`. Its wish is a value, or [what a function makes](use-cases.md#a-wish-made-of-one-value) of one to five |

A `MethodRequestValue` is the outcome of a method that takes such values. A route takes them by `.Taking(…)`, which makes a `TakingRoute` of it, and `.Responding(…)` makes a `RespondingRoute`. A
value of our own is an `IRequestValue`, and a `RequestValueEnvelope` makes one of a function. A class without a package here lives in `AspDeck.Http`.

## Answers to an outcome

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the value as JSON |
| `NoContent204`, `NotFound404`, `Conflict409` | 204, 404 or 409 without a body |
| `JsonCaseAnswer` | a status of ours with the value as JSON |
| `EmptyCaseAnswer` | a status of ours without a body |
| `BodyRefusingCaseAnswer` | what the given answer sends, and stops the start if it has a body |

An answer of our own is an `ICaseAnswer`, and a `CaseAnswerEnvelope` makes one of another. They live in `AspDeck.Http`.

## Logins

| Login | How a caller gets in |
| --- | --- |
| `BasicAuthLogin` | with a client id and a secret |
| `OpenIdLogin` | at a provider with OpenID Connect, in `AspDeck.OpenId` |
| `JoinedLogin` | by any of [several logins](logins.md#several-logins-for-the-same-routes) |
| `MarkReadingLogin` | with an identity that has a `LoginMark`, for a login of our own |

A login of our own is an `ILogin`. `BasicAuthLogin` and `JoinedLogin` live in `AspDeck.Login`, beside a
`LoginEnvelope` that makes a login of functions.

## Login keys

| Login keys | Where they are |
| --- | --- |
| `FolderLoginKeys` | in the files of a folder, without encryption |

Login keys are an `IXmlRepository` of ASP.NET, so its ready classes fit too. An `XmlRepositoryEnvelope` is made
of two functions. A `LoginDataProtectionProvider` locks the cookies of a login of our own with them.

## Accesses

| Access | Whom it lets in |
| --- | --- |
| `EveryoneAccess` | everyone, with or without a login |
| `RoleAccess` | each user with at least one of the roles it names |

## Health checks

| Health check | What it tells |
| --- | --- |
| `AsHealthCheck` | what a function tells |
| `OverlapRefusingHealthCheck` | what another one tells, and a failure while an earlier run hangs, part of `Health` |

A check is an `IHealthCheck` of ASP.NET, and a `HealthCheckEnvelope` makes one of a function. The checks that an app adds by
`AddHealthChecks` of ASP.NET count at the path of each `Health`, and `Degraded` of ASP.NET gets 200.

## Settings

| Settings | Where the values come from |
| --- | --- |
| `AppSettings` | environment variables, user secrets and the `appsettings` files |
| `ConfigurationSettings` | an `IConfiguration` of .NET |
| `GivenSettings` | names and values in the code |
| `SectionSettings` | other settings, below one name |
| `NonEmptySettings` | other settings, without an empty text |
