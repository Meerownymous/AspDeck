namespace Todos.UseCases;

/// <summary>
/// Something left to do, or done.
/// </summary>
public sealed record Todo(Guid Id, string Title, bool Done);
