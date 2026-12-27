using System.Reflection;
using Microsoft.AspNetCore.Http;

namespace AspDeck;

/// <summary>
/// Person or program that is logged in.
/// </summary>
// The id stays the same at every login with one provider. A name or an email the login leaves out is empty.
public sealed record User(Guid Id, string Name, string Email) : IBindableFromHttpContext<User>
{
    /// <summary>
    /// User behind the request, or an exception without one.
    /// </summary>
    public static ValueTask<User?> BindAsync(HttpContext context, ParameterInfo parameter) =>
        ValueTask.FromResult<User?>(
            new LoggedInUsers(context)
                .Take(1)
                .ToArray() is [var user]
                    ? user
                    : throw new InvalidOperationException(
                        $"The request to {context.Request.Path} has no user. "
                        + "Its login has to bring a claim NameIdentifier or \"sub\"."
                    )
        );
}
