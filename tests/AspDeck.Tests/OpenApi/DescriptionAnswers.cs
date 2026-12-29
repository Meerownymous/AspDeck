using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Answers with the part of an app's description that the given names lead to.
/// </summary>
public sealed class DescriptionAnswers(IRoute route, params string[] names) : AnswersEnvelope(
    new JsonPartAnswers(
        new HostAnswers(
            new TestedApp(
                new Routes(
                    new OpenApiRoute(),
                    route.Described()
                )
            )
        ),
        names
    ).Answer
);
