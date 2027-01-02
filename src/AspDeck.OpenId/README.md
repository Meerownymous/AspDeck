# AspDeck.OpenId

AspDeck.OpenId adds the login `OpenIdLogin` to [AspDeck](https://www.nuget.org/packages/AspDeck). Your users log in with
OpenID Connect at a provider such as Microsoft or Keycloak. After that, a cookie keeps them logged in. The package needs
.NET 10.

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
// The login reads the three settings below.
var login = new OpenIdLogin(settings.Section("Login"));

await new WebApp(
    new Url("https://localhost:5002"),
    new Routes(
        new Get("/", () => "Open /login?returnUrl=/me"),
        new RouteGroup("/login",
            new Get("/", new LoginAnswer(login)),
            new Post("/callback", new LoginCallbackAnswer(login))
        ),
        new RouteGroup("/logout",
            new Post("/", new LogoutAnswer(login)),
            new Get("/callback", new LogoutCallbackAnswer(login))
        ),
        new Closed(login, new Get("/me", (User user) => user))
    )
).RunAsync();
```

| Setting | Value |
| --- | --- |
| `Login:Authority` | the address of the provider, such as `https://login.microsoftonline.com/{tenant}/v2.0` |
| `Login:ClientId` | the name that the provider gave your app |
| `Login:Secret` | the secret that the provider gave your app |

| Path | What it does |
| --- | --- |
| `GET /login?returnUrl=/me` | sends you to the provider, and to `/me` after the login |
| `POST /logout` | logs you out of the app and at the provider |
| `/login/callback`, `/logout/callback` | the provider sends you back to these paths. Register both at the provider, with the address of your app in front |

## Parts

| You want | Code |
| --- | --- |
| a second login for other routes | `new OpenIdLogin("staff", settings.Section("Staff"))` |
| to read the roles from a different claim than `roles` | `new OpenIdLogin(settings.Section("Login")).RolesFrom("groups")` |
| users to stay logged in when you replace the container | `new OpenIdLogin(settings.Section("Login"), new FolderLoginKeys("/data/login-keys"))` |
| a second login for the same routes | `new JoinedLogin(new OpenIdLogin(settings.Section("Login")), new BasicAuthLogin(settings.Section("Script")))` |
| to only allow users with a role, inside the `Closed` | `new Open(new RoleAccess("admin"), new Get("/users", () => team.Users()))` |

`team` is your own object. `FolderLoginKeys` is in `AspDeck.LoginKey`, `JoinedLogin` and `BasicAuthLogin` are in
`AspDeck.Login`, and `RoleAccess` is in `AspDeck.Access`.

## Rules

- If a setting is missing or empty, the app doesn't start. The `Authority` also has to use HTTPS, unless the provider
  runs on your own machine.
- Put the secret into user secrets (`Login:Secret`) or an environment variable (`Login__Secret`). Never put it into your
  code.
- Without the cookie, a closed route returns 401. It doesn't redirect to the login, so put a link to `/login` on your
  page.
- To log out, use a form with `method="post"`. A link to `/logout` does nothing.
- Write all four routes of the login, outside of every `Closed`. You can choose their paths. If one is missing or has a
  value in its path, the app doesn't start, and the message shows the line to write.
- If you set the response mode `query`, write the `LoginCallbackAnswer` behind a `Get` instead of a `Post`.
- If you have two `OpenIdLogin`, give the second one a name. Each one has its own cookie and its own four routes, for
  example below `/staff`.
- You can use the same login object in several `Closed` and in a `JoinedLogin`.
- The way back from the provider needs HTTPS. If your app is behind a proxy, add a `ReverseProxy`.
- Protect the folder of `FolderLoginKeys`. Anyone who can read it can log in as any user.

## Links

- [Logins, users and roles](https://github.com/Meerownymous/AspDeck/blob/main/docs/logins.md)
- [Behind a proxy](https://github.com/Meerownymous/AspDeck/blob/main/docs/production.md#behind-a-proxy)
- [Reference of all classes](https://github.com/Meerownymous/AspDeck/blob/main/docs/reference.md)
