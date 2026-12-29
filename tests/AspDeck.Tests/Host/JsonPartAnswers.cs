using System.Text.Json.Nodes;
using AspDeck.Testing;

namespace AspDeck.Tests.Host;

/// <summary>
/// Answers with the part of a JSON that the given names lead to, or an empty text.
/// </summary>
public sealed class JsonPartAnswers(IAnswers inner, params string[] names) : AnswersEnvelope(async request =>
    {
        var answer = await inner.Answer(request);
        return
            answer with
            {
                Body =
                    string.Concat(
                        names
                            .Aggregate(
                                new[] { JsonNode.Parse(answer.Body) }
                                    .OfType<JsonNode>(),
                                (parts, name) =>
                                    parts
                                        .OfType<JsonObject>()
                                        .Select(part => part[name])
                                        .OfType<JsonNode>()
                            ).Select(part => part.ToJsonString())
                    )
            };
    }
);
