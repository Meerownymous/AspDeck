using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using AspDeck.Ingredient;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Login;

/// <summary>
/// Login with a client id and a secret by Basic authentication.
/// </summary>
public sealed class BasicLogin : IngredientEnvelope
{
    public BasicLogin(IConfiguration configuration) : base(
        new AsIngredient(
            builder =>
            {
                builder.Services.AddSingleton(configuration);
                builder.Services.AddAuthorization();
                return builder;
            },
            app =>
            {
                app.UseMiddleware<BasicAuthenticationMiddleware>();
                app.UseAuthorization();
                return app;
            }
        )
    )
    { }

    /// <summary>
    /// Middleware that sets the user of a request with valid credentials.
    /// </summary>
    public sealed class BasicAuthenticationMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        private readonly Lazy<string> clientId = new(() => configuration["Authentication:ClientId"]);
        private readonly Lazy<string> clientSecret = new(() => configuration["Authentication:ClientSecret"]);

        public async Task InvokeAsync(HttpContext context)
        {
            if (!context.Request.Headers.ContainsKey("Authorization"))
            {
                await next(context);
                return;
            }

            try
            {
                var header = AuthenticationHeaderValue.Parse(context.Request.Headers["Authorization"]);
                var credentials = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter)).Split(':');

                if (clientId.Value == credentials[0] && clientSecret.Value == credentials[1])
                {
                    var claims = new[] {
                        new Claim(ClaimTypes.NameIdentifier, credentials[0]),
                        new Claim(ClaimTypes.Name, credentials[1]),
                    };
                    var identity = new ClaimsIdentity(claims, "Basic");
                    context.User = new ClaimsPrincipal(identity);
                }
            }
            catch
            {
                // A header that cannot be read leaves the request without a user.
            }

            await next(context);
        }
    }
}