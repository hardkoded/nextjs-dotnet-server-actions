using System.Collections.Concurrent;

namespace Demo.Api;

public enum Priority
{
    Low,
    Normal,
    High,
}

public sealed record Todo(Guid Id, string Title, bool Done, Priority Priority, DateTimeOffset CreatedAt, string? Notes);

/// <summary>The todos of each user, in memory.</summary>
public sealed class TodoStore
{
    private readonly ConcurrentDictionary<string, List<Todo>> _todos = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyList<Todo> List(string user)
    {
        var todos = For(user);
        lock (todos)
        {
            return [.. todos.OrderBy(t => t.Done).ThenByDescending(t => t.Priority).ThenBy(t => t.CreatedAt)];
        }
    }

    public Todo Add(string user, string title, Priority priority, string? notes)
    {
        var todo = new Todo(Guid.NewGuid(), title, Done: false, priority, DateTimeOffset.UtcNow, notes);
        var todos = For(user);
        lock (todos)
        {
            todos.Add(todo);
        }

        return todo;
    }

    public Todo? SetDone(string user, Guid id, bool done)
    {
        var todos = For(user);
        lock (todos)
        {
            var index = todos.FindIndex(t => t.Id == id);
            return index < 0 ? null : todos[index] = todos[index] with { Done = done };
        }
    }

    public bool Remove(string user, Guid id)
    {
        var todos = For(user);
        lock (todos)
        {
            return todos.RemoveAll(t => t.Id == id) > 0;
        }
    }

    public int RemoveDone(string user)
    {
        var todos = For(user);
        lock (todos)
        {
            return todos.RemoveAll(t => t.Done);
        }
    }

    private List<Todo> For(string user) => _todos.GetOrAdd(user, _ => []);
}
