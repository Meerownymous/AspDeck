using AspDeck.Testing;
using Tonga.Text;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Answers with the paths of a description, one after another.
/// </summary>
public sealed class PathListingAnswers(IAnswers inner) : AnswersEnvelope(async request =>
    {
        var answer = await inner.Answer(request);
        return
            answer with
            {
                Body =
                    new Joined(
                        " ",
                        new DescribedPaths(answer.Body)
                    ).Str()
            };
    }
);
