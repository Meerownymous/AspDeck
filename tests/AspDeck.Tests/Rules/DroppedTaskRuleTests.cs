using AspDeck.Rules;
using Microsoft.CodeAnalysis;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class DroppedTaskRuleTests
{
    [Theory]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { smtp.PostCounted(mail); })", "ValueTask<int>")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { smtp.Post(mail); })", "ValueTask")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { smtp.Send(mail); })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(delegate(string mail) { smtp.Send(mail); })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { if (mail.Length > 0) { smtp.Send(mail); } })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp?.Post(mail))", "ValueTask")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp?.PostCounted(mail))", "ValueTask<int>")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(async mail => smtp.Send(mail))", "Task")]
    [InlineData("new Cycle(\"mails\", pause).Doing(() => smtp.Send(\"ada\").ConfigureAwait(false))", "ConfiguredTaskAwaitable")]
    [InlineData(
        "new Jobs<string>(\"mails\", mails).Doing(mail => smtp.Send(mail).ConfigureAwait(false))",
        "ConfiguredTaskAwaitable"
    )]
    [InlineData(
        "new Jobs<string>(\"mails\", mails).Doing(async mail => { smtp.Send(mail); await smtp.Post(mail); })",
        "Task"
    )]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(async void (string mail) => await smtp.Send(mail))", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing((Action<string>)(async mail => await smtp.Send(mail)))", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(Shop.SendAtOnce)", "async void")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => new List<string> { mail }.ForEach(one => smtp.Send(one)))", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { Drop(); void Drop() { smtp.Send(mail); } })", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(pause.Ticks > 0 ? (string mail) => { smtp.Send(mail); } : (string mail) => smtp.Print(mail))", "Task")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { smtp.Sending(mail); })", "Sending")]
    [InlineData("new Cycle(\"mails\", pause).WithTurns(turns).Doing(() => { smtp.Send(\"ada\"); })", "Task")]
    [InlineData("new Cycle(\"mails\").Doing(() => { smtp.Send(\"ada\"); })", "Task")]
    public void ReportsDroppedTask(string ingredient, string task) =>
        Assert.Equal(
            [$"Nobody waits for this '{task}', so the work counts as done too early. Await it in an async function."],
            new ReportedMessages(
                new DroppedTaskRule(),
                new IngredientCode(ingredient)
            )
        );

    [Theory]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp.PostCounted(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).WithTurns(turns).Doing(mail => smtp.PostCounted(mail))")]
    [InlineData("new Cycle(\"mails\", pause).Doing(() => smtp.PostCounted(\"ada\"))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp.Print(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp.Count(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp.Send(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => smtp.Post(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(smtp.Post)")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(async mail => await smtp.PostCounted(mail))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(async (mail, cancel) => await smtp.PostUntil(mail, cancel))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => { _ = smtp.Send(mail); })")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(mail => Task.Run(() => smtp.Send(mail)))")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(async mail => await Task.WhenAny(smtp.Send(mail), Task.Delay(5)))")]
    [InlineData("new Cycle(\"mails\", pause).Doing(() => smtp.Print(\"ada\"))")]
    [InlineData("new Cycle(\"mails\", pause).Doing(() => smtp.Post(\"ada\"))")]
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
