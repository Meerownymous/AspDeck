namespace Todos.UseCases;

/// <summary>
/// Something to do, or already done.
/// </summary>
public sealed record Todo(Guid Id, string Title, bool Done);
