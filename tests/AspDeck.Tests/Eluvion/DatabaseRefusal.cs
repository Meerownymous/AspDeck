using System.Data.Common;

namespace AspDeck.Tests.Eluvion;

/// <summary>
/// Failure of a database with a SQL state.
/// </summary>
public sealed class DatabaseRefusal(string message, string sqlState, Exception inner) : DbException(message, inner)
{
    public override string SqlState => sqlState;
}
