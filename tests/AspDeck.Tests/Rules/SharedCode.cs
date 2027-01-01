using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code of a project whose routes, login and ingredient answer the refusal of an app.
/// </summary>
public sealed class SharedCode() : TextEnvelope(
    new AsText(
        """
        using System.Security.Claims;
        using AspDeck;
        using AspDeck.Eluvion;
        using AspDeck.Http;
        using AspDeck.Ingredient;
        using Eluvion;
        using Microsoft.AspNetCore.Builder;
        using Microsoft.AspNetCore.Routing;
        using Microsoft.Extensions.DependencyInjection;
        using Replycate;

        namespace Shared;

        public readonly struct Closed : IRefusal
        {
            public object Content() => "Closed";
        }

        public sealed class SharedAnswers() : IngredientEnvelope(
            new RefusalAnswers(new AnswerTo<Closed>(new Conflict409()))
        );

        public sealed class SharedRoutes : IRoute
        {
            public void Configure(WebApplicationBuilder builder) =>
                builder.Services.AddKeyedSingleton<ICaseAnswer>(typeof(Closed), new Conflict409());

            public void Map(IEndpointRouteBuilder endpoints) { }
        }

        public sealed class SharedLogin : ILogin
        {
            public IRoute Route() => new SharedRoutes();

            public string[] Schemes() => new[] { "shared" };

            public bool Knows(ClaimsPrincipal caller) => false;
        }
        """
    )
);
