using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Todos.UseCases;

namespace Todos.Tests;

/// <summary>
/// Answers of the app with the given todos.
/// </summary>
public sealed class TodoAnswers(ITodos todos) : AnswersEnvelope(request =>
    new HostAnswers(
        new TestedApp(
            new Routes(
                new TodoRoutes(todos)
            )
        )
    ).Answer(request)
);
