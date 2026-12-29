using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Encodings.Web;
using AspDeck.Login;
using AspDeck.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AspDeck.Tests.Login;

/// <summary>
/// Login by the header Password that notes each password it checks in the given queue.
/// </summary>
// It lets in the user ada with "tea", and fails at "crash".
public sealed class AttemptNotingLogin(ConcurrentQueue<string> passwords) : LoginEnvelope(
    new MarkReadingLogin(
        nameof(AttemptNotingLogin),
        new AsRoute(builder =>
            builder.Services
                .AddSingleton(passwords)
                .Configure<AuthenticationOptions>(options =>
                    options.AddScheme(
                        nameof(AttemptNotingLogin),
                        scheme => scheme.HandlerType = typeof(PasswordAuthentication)
                    )
                ).AddAuthentication()
        )
    )
)
{
    private sealed class PasswordAuthentication(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ConcurrentQueue<string> passwords
    ) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var password = $"{Request.Headers["Password"]}";
            passwords.Enqueue(password);
            return
                Task.FromResult(
                    password switch
                    {
                        "tea" => AuthenticateResult.Success(Ticket()),
                        "crash" => throw new TimeoutException(),
                        _ => AuthenticateResult.Fail("The password is wrong.")
                    }
                );
        }

        private AuthenticationTicket Ticket() =>
            new(
                new ClaimsPrincipal(
                    new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "ada")], Scheme.Name)
                    {
                        BootstrapContext = new LoginMark(Scheme.Name)
                    }
                ),
                Scheme.Name
            );
    }
}
