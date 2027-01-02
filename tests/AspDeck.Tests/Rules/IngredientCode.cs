using Tonga.Text;

namespace AspDeck.Tests.Rules;

/// <summary>
/// C# code that creates an ingredient, with a mail server and a backlog to use.
/// </summary>
public sealed class IngredientCode(string ingredient) : TextEnvelope(
    new AsText(
        $$"""
        using System;
        using System.Collections.Generic;
        using System.Threading;
        using System.Threading.Tasks;
        using AspDeck;
        using AspDeck.Ingredient;

        public interface ISmtp
        {
            void Print(string mail);
            int Count(string mail);
            Task Send(string mail);
            Sending Sending(string mail);
            ValueTask Post(string mail);
            ValueTask<int> PostCounted(string mail);
            ValueTask PostUntil(string mail, CancellationToken cancel);
        }

        public sealed class Sending(Action send) : Task(send);

        public sealed class Cleanup
        {
            public static implicit operator Func<CancellationToken, Task<int>>(Cleanup _) => _ => Task.FromResult(1);
        }

        public sealed class MailCleanup
        {
            public static implicit operator Func<string, CancellationToken, Task<int>>(MailCleanup _) =>
                (_, _) => Task.FromResult(1);
        }

        public static class Shop
        {
            public static async void SendAtOnce(string mail) => await Task.Yield();

            public static IIngredient Ingredient(ISmtp smtp, IBacklog<string> mails, ITurns turns, TimeSpan pause) =>
                {{ingredient}};
        }
        """
    )
);
