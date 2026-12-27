namespace AspDeck.Testing;

/// <summary>
/// Answers to HTTP requests.
/// </summary>
public interface IAnswers
{
    /// <summary>
    /// Answer to a GET request.
    /// </summary>
    Task<Answer> Answer(string path);

    /// <summary>
    /// Answer to the given request.
    /// </summary>
    Task<Answer> Answer(HttpRequestMessage request);
}
