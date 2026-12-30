# AspDeck.OpenId

AspDeck.OpenId adds the login `OpenIdLogin` to [AspDeck](https://www.nuget.org/packages/AspDeck). People log in at a
provider with OpenID Connect, such as Microsoft or Keycloak, and a cookie keeps them logged in. It needs .NET 10.

```bash
dotnet add package AspDeck.OpenId
```

## A whole app

```csharp
using AspDeck;
using AspDeck.Ingredient;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using Microsoft.Extensions.Hosting;

var settings = new AppSettings();

await new WebApp(
    new Url("https://localhost:5002"),
    new Routes(
        new Get("/", () => "Open /login?returnUrl=/me"),
        new Closed(
            // It reads the three settings below.
            new OpenIdLogin(settings.Section("Login")),
            new Get("/me", (User user) => user)
        )
    )
).RunAsync();
```

| Setting | Value |
| --- | --- |
| `Login:Authority` | address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0` |
| `Login:ClientId` | name that the provider gave the app |
| `Login:Secret` | secret that the provider gave the app |

| Path | What it does |
| --- | --- |
| `GET /login?returnUrl=/me` | leads to the provider and back to `/me` |
| `POST /logout` | ends the login here and at the provider |
| `/login/callback`, `/logout/callback` | the way back. Enter both at the provider, each behind the address of the app |

## Parts

| Want | Code |
| --- | --- |
| a login with a path of its own | `new OpenIdLogin("/staff/login", settings.Section("Staff"))` |
| roles from another claim than `roles` | `new OpenIdLogin(settings.Section("Login")).RolesFrom("groups")` |
| logins that survive a new container | `new OpenIdLogin(settings.Section("Login"), new FolderLoginKeys("/data/login-keys"))` |
| a second login for the same routes | `new JoinedLogin(new OpenIdLogin(settings.Section("Login")), new BasicAuthLogin(settings.Section("Script")))` |
| a role, inside the `Closed` | `new Open(new RoleAccess("admin"), new Get("/users", () => team.Users()))` |

`team` is an object of your own. `FolderLoginKeys` is in `AspDeck.LoginKey`, `JoinedLogin` and `BasicAuthLogin` in
`AspDeck.Login`, `RoleAccess` in `AspDeck.Access`.

## Rules

- A missing or empty setting stops the start. So does an `Authority` without HTTPS, except on your own machine.
- The secret belongs in user secrets (`Login:Secret`) or an environment variable (`Login__Secret`), never in code.
- A closed route answers 401 without the cookie. It redirects nobody, so the page links to `/login`.
- The logout is a form with `method="post"`. A link to `/logout` does nothing.
- Two `OpenIdLogin` need two paths, and each has its own cookie. `/staff/login` has the logout `/staff/logout`, and
  `/callback` behind both.
- One login object may be in several `Closed` and in a `JoinedLogin`.
- The way back needs HTTPS. Behind a proxy, add a `ReverseProxy` to the app.
- Whoever reads the folder of `FolderLoginKeys` can log in as anyone.

## Links

- [Logins, users and roles](https://github.com/Meerownymous/AspDeck/blob/main/docs/logins.md)
- [Behind a proxy](https://github.com/Meerownymous/AspDeck/blob/main/docs/production.md#behind-a-proxy)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
