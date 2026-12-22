using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using NextDotnet.ServerActions;

namespace Demo.Api.Actions;

public sealed class AddTodoForm
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(80, ErrorMessage = "Use at most 80 characters.")]
    public string? Title { get; set; }

    public Priority Priority { get; set; } = Priority.Normal;

    [StringLength(200, ErrorMessage = "Use at most 200 characters.")]
    public string? Notes { get; set; }
}

/// <summary>
/// The actions are instance methods here: the class is created for each call, with its
/// constructor parameters taken from the services. [Authorize] applies to all of them.
/// </summary>
[Authorize]
public sealed class TodoActions(TodoStore store, ServerActionContext context)
{
    private string User => context.User.Identity!.Name!;

    /// <summary>Not a mutation: a server component calls it to read data while it renders.</summary>
    [ServerAction]
    public IReadOnlyList<Todo> GetTodos() => store.List(User);

    [ServerAction]
    public ActionState<Todo> AddTodo(ActionState<Todo>? previous, [FormData] AddTodoForm form)
    {
        var todo = store.Add(User, form.Title!.Trim(), form.Priority, string.IsNullOrWhiteSpace(form.Notes) ? null : form.Notes.Trim());
        context.RevalidatePath("/");
        return ActionState.Success(todo, $"Added “{todo.Title}”.");
    }

    /// <summary>Called from an event handler, with plain arguments.</summary>
    [ServerAction]
    public Todo SetTodoDone(Guid id, bool done)
    {
        var todo = store.SetDone(User, id, done)
            ?? throw new ServerActionException("That todo no longer exists.", "TODO_NOT_FOUND", StatusCodes.Status404NotFound);
        context.RevalidatePath("/");
        return todo;
    }

    [ServerAction]
    public void DeleteTodo(Guid id)
    {
        store.Remove(User, id);
        context.RevalidatePath("/");
    }

    [ServerAction]
    public int ClearCompleted()
    {
        var removed = store.RemoveDone(User);
        context.RevalidatePath("/");
        return removed;
    }
}
