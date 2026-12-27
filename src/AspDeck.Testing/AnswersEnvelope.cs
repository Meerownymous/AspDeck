namespace AspDeck.Testing;

/// <summary>
/// Answers made of the given function.
/// </summary>
public abstract class AnswersEnvelope(Func<HttpRequestMessage, Task<Answer>> requestAsAnswer) : IAnswers
{
    public Task<Answer> Answer(string path) => Answer(new HttpRequestMessage(HttpMethod.Get, path));

    public Task<Answer> Answer(HttpRequestMessage request) => requestAsAnswer(request);
}
