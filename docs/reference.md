# Reference

These tables list all the classes that you can build an app from.

## Ingredients

| Ingredient | What it does |
| --- | --- |
| `Url` | Sets an address that the app listens on. An app can have several. |
| `Routes` | Adds routes: `Get`, `Post`, `Put`, `Patch`, `Delete` or `OpenApiRoute`. You can put them into a `RouteGroup`, an `Open`, a `Closed`, a `Limited`, an `Unlimited`, an `Unredirected`, an `Uncompressed`, a `Described` or an `Intercepted`. |
| `OpenApiDescription` | Describes the routes at `/openapi.json` in development. `.WithClosed()` adds the closed ones. It is in `AspDeck.OpenApi`. |
| `StaticFiles` | Serves the files of a folder below a path to everyone: `new StaticFiles("/", "wwwroot")`. A browser asks for each file again. |
| `FallbackPage` | Returns a file for each path without a route: `new FallbackPage("/", "index.html")`. It needs `StaticFiles`. |
| `ResponseCompression` | Compresses text and JSON over HTTP if the browser asks for it. `.AlsoOverHttps()` does the same over HTTPS. |
| `Https` | Redirects from HTTP to HTTPS, except for an `Unredirected`, and tells browsers to stay there. |
| `ReverseProxy` | Reads protocol, host and IP address of the visitor from the headers of the proxies you list. |
| `UncheckedReverseProxy` | Reads protocol and IP address of the visitor from the headers of any sender. |
| `ForwardedAddress` | Reads protocol, host and IP address of the visitor. You set it up with options of ASP.NET. The two above use it. |
| `Cycle` | Repeats some work after a fixed pause or at [fixed times](cycles.md#run-at-fixed-times). An app can have several. The work is a function or [a use case](cycles.md#let-a-use-case-do-the-work), which `TakingNonNull` of `AspDeck.Eluvion` turns into one. |
| `Jobs` | Does each waiting job of one kind, even after a restart. The app keeps the jobs in an `IBacklog`. The work is a function or [a use case](jobs.md#let-a-use-case-do-the-work), which `TakingJobNonNull` of `AspDeck.Eluvion` turns into one. |
| `TurnTakingWork` | Repeats some work. If it has turns, only one server works at a time. `Cycle`, `Jobs` and `FixedTimesWork` use it. |
| `FixedTimesWork` | Does some work at fixed times. If it has turns, only one server works at a time. `Cycle` uses it. |
| `VerifiedPause` | Stops the app from starting if a pause is below a millisecond or above 49 days. `Cycle` and `Jobs` use it. |
| `NamedRole` | Gives a role to the client with the given name. It ignores [names from a provider](logins.md#a-role-for-one-client). |
| `RoleAddingIngredient` | Adds roles that a function finds for a request. `Roles` and `NamedRole` use it. |
| `Roles` | Gives users your own roles in addition to those from the login. The app asks for them at each request. |
| `TestLogin` | Runs every request of a test as one user with the roles you choose. It is in `AspDeck.Testing`. |
| `AllowedOrigins` | Lists the websites whose pages may call the app. |
| `RequestLimit` | Returns 429 to a caller who sends more requests than the app allows. |
| `AllowedRequests` | Lets more requests from other websites pass the `RequestCheck`. A function decides which ones. |
| `OnError` | Returns your own answer to an exception. It replaces the built-in 500, and the 413 for a body that is too large. |
| `Log` | Writes the log to the targets you choose. They replace those of ASP.NET. |
| `RedactedLog` | Keeps the path, query, user and IP address of a request out of the log. If you list a type, the log only shows the fields you choose. |
| `FailureLog` | Writes the kinds of a failure into the log, such as `PostgresException 28P01`, but never its message. A use case [calls it](use-cases.md#the-log-says-why-it-failed). It is in `AspDeck.Eluvion`. |
| `LogRedaction` | Does the work of a `RedactedLog` before a line reaches any target. Built in. |
| `FallbackOnError` | Returns the built-in 500, even if an `OnError` fails. |
| `RouteChoice` | Chooses the route of a request. If that fails, `OnError` answers. Built in. |
| `RouteMap` | Gives the routes of `Routes` to ASP.NET, before any other ingredient at `Place.Routes` runs. Built in. |
| `RouteCheck` | Stops the app from starting if ASP.NET can't build a route, or if a second route has the path of a login. Built in. |
| `LimitCheck` | Returns 429 to a caller who goes over a `RequestLimit` or a `Limited`. Built in. |
| `VerifiedLimit` | Stops the app from starting if a limit has no number or no time span above zero. `RequestLimit` and `Limited` use it. |
| `AccessCheck` | Returns 401 without a login and 403 without access. The error handling covers it too. Built in. |
| `RequestCheck` | Returns 403 if another website sends a change. It is active if the app has a login with a cookie or Basic Auth, or an `AllowedRequests`. Built in. |
| `StopAtWarnings` | Stops the app from starting if there is a `StartWarning`. |
| `StartWarning` | Logs a warning when the app starts, if a function finds a reason for it. |
| `StartWarningsReport` | Logs each `StartWarning`. If the app has a `StopAtWarnings`, it stops the app from starting. Built in. |
| `RequiredLog` | Stops the app from starting if no target writes the log. Built in. |
| `JsonRules` | Changes the built-in strict rules for JSON with [features](routes.md#missing-and-wrong-values). |
| `StrictJson` | Returns 400 if a value in the JSON is missing or unreadable. Built in. |
| `ParameterValidation` | Returns 400 if a value breaks a [rule](routes.md#rules-for-a-value) such as `[Range]`. Built in. |
| `RefusedValuesReport` | Lists the missing and unreadable values in the 400 of `StrictJson`, which uses it. |
| `OnePerPurposeIngredient` | Makes sure that only one ingredient does a certain task, such as the error handling. |
| `JoinedIngredient` | Combines several ingredients into one. |
| `AsIngredient` | Makes an ingredient from functions. |
| `LazyIngredient` | Makes an ingredient when the app starts, for example with [a number from the settings](settings.md#read-a-value). |

## Features

| Feature | Goes with | What it changes |
| --- | --- | --- |
| `Logging` | `OnError` | The app logs an exception at the level you choose. |
| `NoLogging` | `OnError` | An exception that gets an answer stays out of the log. |
| `GivenLogging` | `OnError` | Your own function logs the exception. |
| `ConsoleTarget` | `Log` | The log goes to the console. |
| `AzureTarget` | `Log` | The log goes to Azure App Service. |
| `ProviderTarget` | `Log` | The log goes to an `ILoggerProvider` of .NET. |
| `ShownFields` | `RedactedLog` | The log only shows the fields of a value that you choose. Short form: `.Showing<T>(…)` |
| `NoCookies` | `AllowedOrigins` | Pages of the websites you list call without the cookie of a login. Short form: `.WithoutCookies()` |
| `CachedFiles` | `StaticFiles` | A browser keeps the files below a path. Short form: `.Cached(…)` |
| `RevalidatedFiles` | `StaticFiles` | A browser asks for each file again. Built in. |
| `ExceptedPath` | `FallbackPage` | An unknown path below the one you give gets 404 or your own result. Short form: `.Except(…)` |
| `HttpsCompression` | `ResponseCompression` | The app also compresses answers over HTTPS. Short form: `.AlsoOverHttps()` |
| `FirstRunTime` | `Cycle` | The first run waits for a time of day. Short form: `.FirstRunAt(…)` |
| `FirstRunDelay` | `Cycle` | The first run waits for a span of time. Short form: `.FirstRunAfter(…)` |
| `DailyRunTime` | `Cycle` | The work runs every day at the same time. Short form: `.DailyAt(…)` |
| `WeeklyRunTime` | `Cycle` | The work runs every week on the same day. Short form: `.WeeklyAt(…)` |
| `MonthlyRunTime` | `Cycle` | The work runs every month on the same day. Short form: `.MonthlyAt(…)` |
| `CronRunTimes` | `Cycle` | The work runs at the times of a cron pattern. Short form: `.At(…)` |
| `DayPickingRunTimes` | `Cycle` | The work runs at times you list, on the days that a function picks. The four above use it. |
| `TurnTaking` | `Cycle`, `Jobs` | The work runs on one server at a time, and the app keeps the turns. You can also pass the turns after the work in the constructor, or use `.WithTurns(…)`. |
| `Parallelism` | `Jobs` | Sets how many jobs run at once, in no fixed order. Short form: `.AtOnce(…)` |
| `Retries` | `Jobs` | Sets how often a failed job is tried, and how long the pauses are. Short form: `.WithRetries(…)` |
| `AddressLimitBypass` | `RequestLimit` | Users with a login pass even if their IP address has used up its limit. Short form: `.UsersBypassAddressLimit()` |
| `HstsMaxAge` | `Https` | Sets how long a browser stays with HTTPS. Short form: `.For(…)` |
| `Subdomains` | `Https` | A browser stays with HTTPS on each subdomain too. Short form: `.WithSubdomains()` |
| `CamelCaseEnums` | `JsonRules` | The app writes the names of enums in camelCase, and reads them in any case. |
| `UncheckedNulls` | `JsonRules` | A value in the JSON of requests and answers can be null, even if it isn't nullable, such as a `string`. |
| `RolesClaim` | `OpenIdLogin` | Sets the claim that has the roles. It is in `AspDeck.OpenId`. Short form: `.RolesFrom(…)` |
| `JoinedFeature` | every ingredient with features | Combines several features into one. |

`StaticFiles` and `FallbackPage` use `ProblemCopyingResult`, `FileHiddenRoutes`, `NormalizedPaths`, `DeeperPaths`,
`ServedFolder` and `FolderFileProvider`.

## Storages for tests

| Storage | What it keeps in memory |
| --- | --- |
| `RamTurns` | the turns of a `Cycle` or of `Jobs`, as an `ITurns` |
| `RamBacklog` | the jobs that you pass in or that are in your own queue, as an `IBacklog` |

You find them in `AspDeck.Testing`, together with `JumpingClock`. That is a `TimeProvider` that jumps to the end of each
wait. The page about tests shows how to test [a job](tests.md#test-a-job),
[a turn](tests.md#test-work-that-several-servers-share) and [a failed job with the clock](tests.md#test-a-failed-job).

## Pauses between tries

| Pauses | How often a failed job is tried |
| --- | --- |
| `GrowingPauses` | 14 times, or as often as you say. Each pause is twice as long as the one before. |
| `EndlessTries` | Again and again. It uses the pauses of another list, and then repeats the last one forever. |
| `SingleTry` | Once. |

Each of them is an `IEnumerable<TimeSpan>` of .NET, so you can also pass your own list.

## Answers of a route

| Answer | What a route sends |
| --- | --- |
| `AsHttpAnswer` | the result of a function. An outcome of Replycate gets its usual answer. |
| `UsualHttpAnswer` | the same, without anything else at the endpoint. `AsHttpAnswer` uses it by itself. |
| `RespondingHttpAnswer` | an answer for each of one to six outcomes |
| `RespondingResultHttpAnswer` | a result of ASP.NET for each of one to six outcomes |
| `RespondingMixedHttpAnswer` | a result of ASP.NET for the first of two to six outcomes, and an answer for each of the others |
| `TakingHttpAnswer` | the usual answer to the outcome of a use case, in `AspDeck.Eluvion`. Its wish is a value, or [what a function makes](use-cases.md#a-wish-made-of-one-value) from one to five values. |
| `OutcomelessHttpAnswer` | an answer without a body, after a method that returns nothing is done |
| `OutcomeHttpAnswer` | the result that a function makes from an outcome |
| `StatusListingHttpAnswer` | the result that a function makes from an outcome. It also lists each fixed status. |
| `MissingHttpAnswer` | nothing. The app doesn't start, and the exception shows the text you pass in. |

To write your own answer, implement `IHttpAnswer`. You can also inherit from `HttpAnswerEnvelope`, which takes functions or
another answer. Classes without a package here are in `AspDeck.Http`. You can also pass a list directly to a `Get`.

## Values of a request

| Value | What a route takes |
| --- | --- |
| `JsonBody` | the JSON body as a record, checked by the [rules of the record](routes.md#rules-for-a-value) |
| `Base64Body` | the text that the body has as Base64 |
| `JsonText` | the record in the JSON of another value's text, checked like a `JsonBody` |
| `RouteValue` | the value at a placeholder of the path |
| `QueryValue` | the value at a name of the [query](routes.md#a-value-from-the-query), or a fallback |
| `RouteEnum` | the value of an [enum](routes.md#an-enum-in-the-path), by its name at a placeholder of the path |
| `TextMappingRouteValue` | the value at a placeholder of the path. A function changes the text before it is read. |
| `LoggedInUser` | the `User` who sent the request |
| `ParameterRequestValue` | what ASP.NET reads for the parameter of a function, such as a header |
| `JoinedRequestValue` | two to five values as one |
| `SizeLimitedBody` | another value, from a body of limited size. For a `JsonBody`, you also get it with `.SizeLimited(bytes)`. |
| `RangedRequestValue` | a number of another value, if it is in a range. For a `QueryValue` or a `RouteValue`, you also get it with `.Ranged(min, max)`. |
| `EmptyRequestValue` | nothing |
| `BodyExpectingValue` | another value. The app doesn't start if the HTTP method has no body. |
| `IncompleteListRefusingValue` | another value that was read from JSON. It refuses a [null in a list](routes.md#a-null-in-a-list). |
| `ProblemDescribingValue` | another value. OpenAPI describes its 400 with the list of errors. |

A `MethodRequestValue` is the outcome of a method that takes such values. You give a route its values with `.Taking(…)`,
which returns a `TakingRoute`. Then `.Responding(…)` returns a `RespondingRoute`.

To write your own value, implement `IRequestValue`. You can also inherit from `RequestValueEnvelope`, which takes a function.
Classes without a package here are in `AspDeck.Http`.

## Answers to an outcome

| Answer | What it sends |
| --- | --- |
| `Ok200`, `Created201`, `Unprocessable422` | 200, 201 or 422 with the value as JSON |
| `NoContent204`, `NotFound404`, `Conflict409`, `Unavailable503` | 204, 404, 409 or 503 without a body |
| `JsonCaseAnswer` | a status you choose, with the value as JSON |
| `EmptyCaseAnswer` | a status you choose, without a body |
| `ContentCaseAnswer` | a status you choose, with a text as it is and everything else as JSON |
| `UsualCaseAnswer` | the [usual answer](use-cases.md#the-usual-answer-to-an-outcome) to an outcome, or to each case of a `OneOf`. A route uses it by itself. |
| `GoodCaseAnswer` | the usual answer to an outcome of a class that is no refusal. A route uses it by itself. |
| `ContentGivingCaseAnswer` | another answer, with the content of a refusal instead of the refusal. A route uses it by itself. |
| `BodyRefusingCaseAnswer` | the same as the answer you give it. If that answer has a body, the app doesn't start. |

To write your own answer, implement `ICaseAnswer`. You can also inherit from `CaseAnswerEnvelope`, which takes another
answer. Classes without a package here are in `AspDeck.Http`.

## Logins

| Login | How a caller logs in |
| --- | --- |
| `BasicAuthLogin` | with a client id and a secret |
| `ApiKeyLogin` | with an [API key](logins.md#let-programs-in-with-an-api-key) |
| `OpenIdLogin` | at a provider with OpenID Connect. It needs the four routes below and is in `AspDeck.OpenId`. |
| `JoinedLogin` | with any of [several logins](logins.md#several-logins-for-the-same-routes) |
| `AuthorizationHeaderLogin` | with credentials in the header `Authorization`. `BasicAuthLogin` and `ApiKeyLogin` use it. |
| `MarkReadingLogin` | with an identity that has a `LoginMark`. You use it to build your own login. |

An `OpenIdLogin` needs [a route for each of these answers](logins.md#log-in-at-a-provider):

| Answer | Route | What it does |
| --- | --- | --- |
| `LoginAnswer` | `Get` | sends the user to the provider |
| `LoginCallbackAnswer` | `Post`, or `Get` with the response mode `query` | lets in the user who comes back from the provider |
| `LogoutAnswer` | `Post` | logs the user out of the app and at the provider |
| `LogoutCallbackAnswer` | `Get` | sends the user to the page after the logout |

They use `LoginPartAnswer`, `PageVerifyingAnswer` and `CallbackPaths`.

To write your own login, implement `ILogin`. You can also inherit from `LoginEnvelope`, which takes functions. It is in
`AspDeck.Login`, like `BasicAuthLogin`, `ApiKeyLogin` and `JoinedLogin`.

## Login keys

| Login keys | Where they are |
| --- | --- |
| `FolderLoginKeys` | in the files of a folder, without encryption |

Login keys are an `IXmlRepository` of ASP.NET, so you can also use the classes that already exist for it. To write your
own, inherit from `XmlRepositoryEnvelope`, which takes two functions. If you write your own login, a
`LoginDataProtectionProvider` encrypts its cookies with these keys.

## Accesses

| Access | Who gets in |
| --- | --- |
| `EveryoneAccess` | everyone, with or without a login |
| `RoleAccess` | each user who has at least one of the roles you list |

## Rules of the analyzers

| Rule | Package | What it reports |
| --- | --- | --- |
| [`DECK1001_UnfillableRecord`](adr/0011-an-app-brings-its-analyzer.md) | `AspDeck` | a `Get` or `Delete` takes a record that only a body could fill |
| [`DECK1002_DroppedTask`](adr/0011-an-app-brings-its-analyzer.md) | `AspDeck` | the work of a `Cycle` or `Jobs` ignores a `Task` |
| [`DECK1003_UnansweredRefusal`](adr/0057-a-common-outcome-has-a-usual-answer.md) | `AspDeck` | a route leaves an `IRefusal` of your app without an answer |
| [`DECK2001_RoutePathLine`](rules/DECK2001_RoutePathLine.md) | `AspDeck.Snippers` | the path of a route stands on a line below it |
| [`DECK2002_ScatteredRoutes`](rules/DECK2002_ScatteredRoutes.md) | `AspDeck.Snippers` | routes begin with the same part, and no `RouteGroup` holds them |
| [`DECK2003_ExposedStep`](rules/DECK2003_ExposedStep.md) | `AspDeck.Snippers` | a part of the app contains a step, a chain or a retry of Eluvion |
| [`DECK2004_BusyLambda`](rules/DECK2004_BusyLambda.md) | `AspDeck.Snippers` | a lambda in `.Taking(…)` does more than fill the wish, or a lambda asks a memory of Apia |

`AspDeck.Snippers` comes as two packages. With `AspDeck.Snippers.Harsh` a broken rule fails the build, and with
`AspDeck.Snippers.Tolerant` it is a warning.

## Settings

| Settings | Where the values come from |
| --- | --- |
| `AppSettings` | environment variables, user secrets and the `appsettings` files |
| `ConfigurationSettings` | an `IConfiguration` of .NET |
| `GivenSettings` | names and values in the code |
| `SectionSettings` | the part of other settings below one name |
| `NonEmptySettings` | other settings. It throws if a value is an empty text. |

`.Ranged(min, max).Value()` behind a number returns the number, or throws if it is outside of the range. `.Ranged(…)`
makes a `RangedNonNull`, and its `.Value()` checks the range.
