# Tests

This page has the details of tests in memory. The [tea shop guide](tea-shop.md#a-test-checks-that-the-orders-stay-closed) has the first ones.

## Ask an app

> **Ada:** As a user, I want an app that still works after each change.\
> **Dev:** As a developer, I want many tests at once, and none to wait for a port.

A test project adds the package `AspDeck.Testing`. It comes with version 0.7.0, and until then we [take the code from GitHub](../README.md#starting-from-scratch). Its `TestedApp` takes the same ingredients as a `WebApp`:

```csharp
// The app starts, answers GET /orders and is gone again.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "[]"),
    await new HostAnswers(
        new TestedApp(new Routes(new OrderRoutes(orders)))
    ).Answer("/orders")
);
```

An `Answer` is a record of status and body, so any test framework compares it. `HostAnswers` takes every
host with the test server of ASP.NET, with or without AspDeck. Its `Answer` takes an `HttpRequestMessage` too:

```csharp
new HttpRequestMessage(HttpMethod.Delete, "/orders/7")
```

A `TestedApp` opens no port. It may keep the `Url` of the app, and several with the same one run side by side.

A test runs in the folder of the test project, which has no `wwwroot`. An app with `StaticFiles` finds the one of its own
project if we name that project, `Shop` say:

```csharp
new TestedApp(
    () => WebApplication.CreateBuilder(
        new WebApplicationOptions { ApplicationName = "Shop" }
    ),
    new StaticFiles()
)
```

If a test asks an app several times or looks at a header, it takes an `HttpClient`:

```csharp
using var app =
    new TestedApp(new Routes(new OrderRoutes(orders)));
await app.StartAsync();
using var client = app.GetTestClient();
using var response = await client.GetAsync("/orders");
var contentType = response.Content.Headers.ContentType;
```

`GetTestClient()` comes from `Microsoft.AspNetCore.TestHost`. Its client follows no redirect and keeps no cookie.

## Log in a user

> **Ada:** As a user, I want my drafts closed to everyone but editors.\
> **Dev:** As a developer, I want a test to show who may use which route.

`TestLogin` runs every request as one user with the roles we give it:

```csharp
var drafts =
    new Routes(
        new Open(
            new RoleAccess("editor"),
            new Get("/drafts", () => "Green tea")
        )
    );

// Ada is an editor and reads the drafts.
Assert.Equal(
    new Answer(HttpStatusCode.OK, "Green tea"),
    await new HostAnswers(
        new TestedApp(new TestLogin("ada", "editor"), drafts)
    ).Answer("/drafts")
);

// Bob has no role and gets 403.
Assert.Equal(
    new Answer(HttpStatusCode.Forbidden, ""),
    await new HostAnswers(
        new TestedApp(new TestLogin("bob"), drafts)
    ).Answer("/drafts")
);
```

The user also gets into each `Closed`, whatever login it takes, so a test needs no secret. To test a request without a user, we leave `TestLogin` out and keep the login of the app.
