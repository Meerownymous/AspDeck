using AspDeck.Ingredient;
using AspDeck.Testing;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a real server that starts anew for each request.
/// </summary>
public sealed class ServerAnswers(params IIngredient[] ingredients) : AnswersEnvelope(async request =>
    {
        var url =
            new UnusedUrl()
                .Str();
        using var app =
            new WebApp(
                new Url(url),
                new JoinedIngredient(ingredients)
            );
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(url) };
        using var response = await client.SendAsync(request);
        return
            new Answer(
                response.StatusCode,
                await response.Content.ReadAsStringAsync()
            );
    }
);
