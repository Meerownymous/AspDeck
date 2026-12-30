using Xunit;

namespace AspDeck.Tests.Todos;

/// <summary>
/// C# code for zero to five values, each with one way to write a method that takes them.
/// </summary>
// The word "cases" is a placeholder for the outcomes of the method.
public sealed class OutcomeMethodForms : TheoryData<string, string>
{
    public OutcomeMethodForms()
    {
        Add("", "() => cases");
        Add("", "() => Task.FromResult(cases)");
        Add("", "cancel => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
        Add("new RouteValue<Guid>(\"id\")", "a => cases");
        Add("new RouteValue<Guid>(\"id\")", "a => Task.FromResult(cases)");
        Add("new RouteValue<Guid>(\"id\")", "(a, cancel) => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b) => cases");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b) => Task.FromResult(cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, cancel) => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c) => cases");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c) => Task.FromResult(cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, cancel) => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d) => cases");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d) => Task.FromResult(cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d, cancel) => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d, e) => cases");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d, e) => Task.FromResult(cases)");
        Add("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "(a, b, c, d, e, cancel) => Task.FromResult(cancel.CanBeCanceled ? cases : cases)");
    }
}
