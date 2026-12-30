using AspDeck.Testing;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers of a running <see cref="VisitedApp"/> to a visitor with the given IP address.
/// </summary>
public sealed class VisitorAnswers(string address, VisitedApp app) : AnswersEnvelope(request =>
    {
        request.Headers.Add("Visitor", address);
        return new RunningAnswers(app)
            .Answer(request);
    }
);
