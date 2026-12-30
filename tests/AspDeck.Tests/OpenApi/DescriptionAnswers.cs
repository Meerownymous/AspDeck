using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Answers with only the part of an app's description at the given names.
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
