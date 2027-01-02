# AspDeck.Testing

With AspDeck.Testing, your tests run an [AspDeck](https://www.nuget.org/packages/AspDeck) app in memory, without a port.
It needs .NET 10 and works with every test framework.

```bash
dotnet add package AspDeck.Testing
```

## A whole test

This one uses xUnit:

```csharp
using System.Net;
using System.Threading.Tasks;
using AspDeck.Access;
using AspDeck.Route;
using AspDeck.Testing;
using Xunit;

public sealed class DraftTests
{
    [Fact]
    public async Task ShowsDraftsToEditor() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    // Every request comes from ada, who is an editor.
                    new TestLogin("ada", "editor"),
                    new Routes(
                        new Open(
                            new RoleAccess("editor"),
                            new Get("/drafts", () => "Green tea")
                        )
                    )
                )
            ).Answer("/drafts")
        );
}
```

## Parts

| You want | Code |
| --- | --- |
| to run an app in memory, with the same ingredients as a `WebApp` | `new TestedApp(new Routes(new Get("/hello", () => "Hello!")))` |
| the answer to one `GET` | `await new HostAnswers(app).Answer("/hello")` |
| the answer to any other request | `await new HostAnswers(app).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))` |
| to read headers or send several requests | `await app.StartAsync(); using var client = app.GetTestClient();` |
| to be logged in as a user with roles | `new TestLogin("ada", "editor", "admin")` |
| to keep the jobs of a `Jobs` in memory | `new RamBacklog<Mail>(mail, otherMail)` |
| to keep turns in memory, as if several servers shared them | `new Jobs<Mail>("mails", new RamBacklog<Mail>(mail)).WithTurns(new RamTurns()).Doing((job, cancel) => smtp.Send(job, cancel))` |
| to test a retry without waiting for it | `var clock = new JumpingClock(start); new Jobs<Mail>("mails", new RamBacklog<Mail>(clock, mail), TimeSpan.FromSeconds(5), clock).Doing((job, cancel) => smtp.Send(job, cancel))` |
| to choose the settings in the test | `new GivenSettings(("Login:ClientId", "ada"), ("Login:Secret", "tea"))` |

`app` is a `TestedApp`. It is an `IHost`, so declare it with `using`. `GetTestClient` is in
`Microsoft.AspNetCore.TestHost`, and `GivenSettings` is in `AspDeck.Setting`.

## Rules

- `HostAnswers` starts the app, sends one request and disposes the app. For several requests, use the `HttpClient`.
- An `Answer` has the status and the body as text. You get JSON as text too: `"[]"`.
- With `TestLogin` you can use the routes in every `Closed`, whatever login it has. If a route needs a role that the
  user doesn't have, you still get 403. To test a request without a user, leave `TestLogin` out.
- The test client doesn't follow redirects and doesn't keep cookies. If the app has `Https`, ask for the whole address,
  such as `https://localhost/hello`.
- To wait for a job, create a `TaskCompletionSource` and complete it in the work of the job. Then await it in the test,
  with a time limit.
- `JumpingClock` jumps to the end of each wait. Use it for only one `Cycle` or one `Jobs`, without turns and without
  `.AtOnce(…)`.
- `RamBacklog` and `RamTurns` lose everything when the process ends, so don't use them in production.
- `StaticFiles` only finds the `wwwroot` of your app's project if you tell the test which project that is. The page
  about tests below shows how.

## Links

- [Tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
