using AspDeck.LogLine;
using AspDeck.Tests.Logger;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.LogLine;

// The tests of one collection run one after another, because they share the error output.
[Collection("Error output")]
public sealed class FallbackPrintingLoggerTests
{
    [Fact]
    public void PrintsLineIfLogFails()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        Console.SetError(printed);
        new FallbackPrintingLogger(new ErrorRefusingLogger())
            .LogError(new FormatException("no number"), "The job {Job} failed.", "mails");
        Console.SetError(standardError);

        Assert.Contains("The job mails failed. System.FormatException: no number", printed.ToString());
    }
}
