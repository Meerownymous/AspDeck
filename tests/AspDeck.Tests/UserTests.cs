using System.Net;
using System.Security.Claims;
using System.Text.Json;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests;

public sealed class UserTests
{
    [Theory]
    [InlineData(ClaimTypes.NameIdentifier, ClaimTypes.Name, ClaimTypes.Email)]
    [InlineData("sub", "name", "email")]
    public async Task ReachesRoute(string keyClaim, string nameClaim, string emailClaim) =>
        // Apps store this id, so it never changes.
        Assert.Equal(
            new User(
                Guid.Parse("0fd1609d-93cb-8ce9-8ad0-e07b03426924"),
                "Ada",
                "ada@shop.example"
            ),
            JsonSerializer.Deserialize<User>(
                (
                    await new CookieSendingAnswers(
                        new TestedApp(
                            new Routes(
                                new CookieRoute(
                                    new ClaimsIdentity(
                                        [
                                            new Claim(keyClaim, "42", ClaimValueTypes.String, "Google"),
                                            new Claim(nameClaim, "Ada"),
                                            new Claim(emailClaim, "ada@shop.example")
                                        ],
                                        "Federation"
                                    )
                                ),
                                new Get("/me", [Authorize] (User user) => user)
                            )
                        )
                    ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
                ).Body,
                JsonSerializerOptions.Web
            )
        );

    [Theory]
    [InlineData("Google", "Federation", "0fd1609d-93cb-8ce9-8ad0-e07b03426924")]
    [InlineData("Microsoft", "Federation", "a00c9893-05fd-8d33-b6c0-95a0bdab823b")]
    // A claim without an issuer takes the name of its login.
    [InlineData(ClaimsIdentity.DefaultIssuer, "Google", "0fd1609d-93cb-8ce9-8ad0-e07b03426924")]
    [InlineData(ClaimsIdentity.DefaultIssuer, "Microsoft", "a00c9893-05fd-8d33-b6c0-95a0bdab823b")]
    public async Task HasIdOfItsProvider(string issuer, string loginName, string id) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{id}\""),
            await new CookieSendingAnswers(
                new TestedApp(
                    new Routes(
                        new CookieRoute(
                            new ClaimsIdentity(
                                [new Claim(ClaimTypes.NameIdentifier, "42", ClaimValueTypes.String, issuer)],
                                loginName
                            )
                        ),
                        new Get("/me", [Authorize] (User user) => user.Id)
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );

    [Fact]
    public async Task KeepsIdOfBasicAuthAtEachStart() =>
        Assert.Equal(
            new Answer(
                HttpStatusCode.OK,
                """{"id":"49cb00ca-da5c-8679-b3f0-05a486b89982","name":"ada","email":""}"""
            ),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new BasicAuthApp(
                    "green tea",
                    new Get("/me", (User user) => user)
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );

    [Fact]
    public async Task IsUserOfTestLogin() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "ada"),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ada"),
                    new Routes(
                        new Closed(
                            new RoleGivingCookieLogin(),
                            new Get("/me", (User user) => user.Name)
                        )
                    )
                )
            ).Answer("/me")
        );

    [Theory]
    [InlineData("Cookies", "Other")]
    [InlineData("Other", "Cookies")]
    public async Task ComesFromLoginOfClosed(string firstLogin, string secondLogin) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Cookies"),
            await new CookieSendingAnswers(
                new TestedApp(
                    new Routes(
                        new CookieRoute(
                            new ClaimsIdentity(
                                [new Claim("sub", "1"), new Claim("name", firstLogin)],
                                firstLogin
                            ),
                            new ClaimsIdentity(
                                [new Claim("sub", "2"), new Claim("name", secondLogin)],
                                secondLogin
                            )
                        ),
                        new Closed(
                            new CookieReadingLogin(),
                            new Get("/me", (User user) => user.Name)
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
        );

    [Theory]
    [InlineData("nickname", "ada")]
    [InlineData(ClaimTypes.NameIdentifier, "")]
    public async Task IsMissingWithoutKey(string claimName, string value) =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new CookieRoute(
                                new ClaimsIdentity([new Claim(claimName, value)], "Google")
                            ),
                            new Get("/me", [Authorize] (User user) => user.Name)
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
            ).Status
        );

    [Fact]
    public async Task IsMissingWithoutKeyFromLoginOfClosed() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new CookieRoute(
                                new ClaimsIdentity([new Claim("name", "Ada")], "Cookies"),
                                new ClaimsIdentity([new Claim("sub", "2"), new Claim("name", "Bob")], "Other")
                            ),
                            new Closed(
                                new CookieReadingLogin(),
                                new Get("/me", (User user) => user.Name)
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/me"))
            ).Status
        );

    [Fact]
    public void LeavesOutIdentityWithoutLogin() =>
        // A claims transformation may add an identity nobody has checked.
        Assert.Equal(
            "Ada",
            new LoggedInUsers(
                new DefaultHttpContext
                {
                    User =
                        new ClaimsPrincipal(
                            [
                                new ClaimsIdentity([new Claim("sub", "1"), new Claim("name", "Bob")]),
                                new ClaimsIdentity([new Claim("sub", "2"), new Claim("name", "Ada")], "Google")
                            ]
                        )
                }
            ).First().Name
        );
}
