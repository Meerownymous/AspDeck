using AspDeck.Rules;
using Microsoft.CodeAnalysis;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class DroppedTaskRuleTests
{
    [Theory]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.PostCounted(mail))", "ValueTask<int>")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.PostCounted(mail), turns)", "ValueTask<int>")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { smtp.PostCounted(mail); })", "ValueTask<int>")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { smtp.Post(mail); })", "ValueTask")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { smtp.Send(mail); })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, delegate(string mail) { smtp.Send(mail); })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { if (mail.Length > 0) { smtp.Send(mail); } })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp?.Post(mail))", "ValueTask")]
    [InlineData(
        "new Jobs<string>(\"mails\", mails, mail => smtp.Send(mail).ConfigureAwait(false))",
        "ConfiguredTaskAwaitable"
    )]
    [InlineData(
        "new Jobs<string>(\"mails\", mails, async mail => { smtp.Send(mail); await smtp.Post(mail); })",
        "Task"
    )]
    [InlineData("new Jobs<string>(\"mails\", mails, async void (string mail) => await smtp.Send(mail))", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails, (Action<string>)(async mail => await smtp.Send(mail)))", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails, Shop.SendAtOnce)", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => new List<string> { mail }.ForEach(one => smtp.Send(one)))", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { Drop(); void Drop() { smtp.Send(mail); } })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, pause.Ticks > 0 ? (string mail) => { smtp.Send(mail); } : (string mail) => smtp.Print(mail))", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { smtp.Sending(mail); })", "Sending")]
    [InlineData("new Cycle(\"mails\", pause, () => smtp.PostCounted(\"ada\"))", "ValueTask<int>")]
    [InlineData("new Cycle(\"mails\", pause, () => { smtp.Send(\"ada\"); }, turns)", "Task")]
    [InlineData("new Cycle(\"mails\", () => { smtp.Send(\"ada\"); })", "Task")]
    public void ReportsDroppedTask(string ingredient, string task) =>
        Assert.Equal(
            [$"Nobody waits for this '{task}', so the work counts as done too early. Await it in an async function."],
            new ReportedMessages(
                new DroppedTaskRule(),
                new IngredientCode(ingredient)
            )
        );

    [Theory]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.Print(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.Count(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.Send(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => smtp.Post(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails, smtp.Post)")]
    [InlineData("new Jobs<string>(\"mails\", mails, async mail => await smtp.PostCounted(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails, async (mail, cancel) => await smtp.PostUntil(mail, cancel))")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => { _ = smtp.Send(mail); })")]
    [InlineData("new Jobs<string>(\"mails\", mails, mail => Task.Run(() => smtp.Send(mail)))")]
    [InlineData("new Jobs<string>(\"mails\", mails, async mail => await Task.WhenAny(smtp.Send(mail), Task.Delay(5)))")]
    [InlineData("new Cycle(\"mails\", pause, () => smtp.Print(\"ada\"))")]
    [InlineData("new Cycle(\"mails\", pause, () => smtp.Post(\"ada\"))")]
    public void PassesOtherWork(string ingredient) =>
        Assert.Empty(
            new ReportedMessages(
                new DroppedTaskRule(),
                new IngredientCode(ingredient)
            )
        );

    [Fact]
    public void StopsBuild() =>
        Assert.Equal(
            DiagnosticSeverity.Error,
            Assert
                .Single(new DroppedTaskRule().SupportedDiagnostics)
                .DefaultSeverity
        );
}
