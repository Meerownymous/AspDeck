# AspDeck.Testing

AspDeck.Testing runs an [AspDeck](https://www.nuget.org/packages/AspDeck) app in memory for a test, without a port. It needs
.NET 10 and works with every test framework.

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
                    // Each request comes from ada, an editor.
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

| Want | Code |
| --- | --- |
| an app in memory, with the ingredients of a `WebApp` | `new TestedApp(new Routes(new Get("/hello", () => "Hello!")))` |
| one answer to a `GET` | `await new HostAnswers(app).Answer("/hello")` |
| one answer to any request | `await new HostAnswers(app).Answer(new HttpRequestMessage(HttpMethod.Delete, "/orders/7"))` |
| headers, or several requests | `await app.StartAsync(); using var client = app.GetTestClient();` |
| a user with roles | `new TestLogin("ada", "editor", "admin")` |
| jobs in memory, for `Jobs` | `new RamBacklog<Mail>(mail, otherMail)` |
| turns in memory, as several servers share them | `new Jobs<Mail>("mails", new RamBacklog<Mail>(mail), (job, cancel) => smtp.Send(job, cancel), new RamTurns())` |
| a retry without its wait | `var clock = new JumpingClock(start); new Jobs<Mail>("mails", new RamBacklog<Mail>(clock, mail), (job, cancel) => smtp.Send(job, cancel), TimeSpan.FromSeconds(5), clock)` |
| settings | `new GivenSettings(("Login:ClientId", "ada"), ("Login:Secret", "tea"))` |

`app` is a `TestedApp`, an `IHost` to put into a `using`. `GetTestClient` is in `Microsoft.AspNetCore.TestHost`, `GivenSettings` in `AspDeck.Setting`.

## Rules

- `HostAnswers` starts the app, asks once and disposes it. For several requests, take the `HttpClient`.
- An `Answer` has the status and the body as text. JSON is a text too: `"[]"`.
- `TestLogin` opens each `Closed`, whatever its login. A role it lacks still gives 403. Leave it out to test a
  request without a user.
- The test client follows no redirect and keeps no cookie. An app with `Https` needs `https://localhost/hello`.
- To wait for a job, let its work set a `TaskCompletionSource`, and await that with a time limit.
- `JumpingClock` jumps to the end of each wait. It fits one `Cycle` or one `Jobs`, without turns and without `.AtOnce(…)`.
- `RamBacklog` and `RamTurns` forget everything with the process, so they fit no app in production.
- `StaticFiles` finds the `wwwroot` of the app's project only if the test names that project.

## Links

- [Tests](https://github.com/Meerownymous/AspDeck/blob/main/docs/tests.md)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
