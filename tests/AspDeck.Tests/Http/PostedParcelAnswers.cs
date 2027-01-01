using AspDeck.Testing;

namespace AspDeck.Tests.Http;

/// <summary>
/// Answers of an app to a parcel that is sent as JSON.
/// </summary>
public sealed class PostedParcelAnswers(string json, params IIngredient[] ingredients) : AnswersEnvelope(request =>
    new HostAnswers(new TestedApp(ingredients))
        .Answer(
            new HttpRequestMessage(HttpMethod.Post, request.RequestUri)
            {
                Content = new StringContent(json, null, "application/json")
            }
        )
)
{
    /// <summary>
    /// Answers to a parcel that weighs zero kilograms.
    /// </summary>
    public PostedParcelAnswers(params IIngredient[] ingredients) : this(
        """{"kilograms":0,"address":{"town":"Bern"},"items":[]}""",
        ingredients
    )
    { }
}
