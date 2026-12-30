using Eluvion.Effect;

namespace Todos.UseCases;

/// <summary>
/// Saves a todo.
/// </summary>
public sealed class InTodos(ITodos todos) : EffectEnvelope<Todo>(todos.Save);
