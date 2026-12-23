---
title: Forms
description: Bind the FormData of a form to a C# class, read files, and give an action the shape useActionState expects.
---

A parameter marked `[FormData]` receives the `FormData` of a form submission. In TypeScript it is typed `FormData`, so the function can be passed straight to `<form action>`.

## A form without state

```csharp
public sealed class RenameForm
{
    [Required]
    public string? Title { get; set; }
}

[ServerAction]
public void Rename([FormData] RenameForm form) { ... }
```

```tsx
<form action={rename}>
  <input name="title" />
  <button>Save</button>
</form>
```

## A form with `useActionState`

React calls the action of `useActionState` with `(previousState, formData)` and keeps what it returns. Give the method that shape and return `ActionState<T>`:

```csharp
public sealed class AddTodoForm
{
    [Required(ErrorMessage = "Enter a title.")]
    [StringLength(80, ErrorMessage = "Use at most 80 characters.")]
    public string? Title { get; set; }

    public Priority Priority { get; set; } = Priority.Normal;
}

[ServerAction]
public ActionState<Todo> AddTodo(ActionState<Todo>? previous, [FormData] AddTodoForm form)
{
    var todo = store.Add(User, form.Title!.Trim(), form.Priority);
    context.RevalidatePath("/");
    return ActionState.Success(todo, $"Added “{todo.Title}”.");
}
```

The generated function is `addTodo(previous: ActionState<Todo> | null, form: FormData): Promise<ActionState<Todo>>`:

```tsx
'use client'
import { useActionState } from 'react'
import { addTodo } from '@/actions/todo'

export function AddTodoForm() {
  const [state, action, pending] = useActionState(addTodo, null)
  return (
    <form action={action}>
      <input name="title" aria-invalid={!!state?.fieldErrors?.title} />
      <p>{state?.fieldErrors?.title?.join(' ')}</p>
      <select name="priority" defaultValue="Normal">
        <option>Low</option>
        <option>Normal</option>
        <option>High</option>
      </select>
      <button disabled={pending}>{pending ? 'Adding…' : 'Add'}</button>
      {state?.ok && <p>{state.message}</p>}
    </form>
  )
}
```

When the title is empty, the method does not run: the validation failure comes back as `{ ok: false, code: 'VALIDATION_FAILED', fieldErrors: { title: ['Enter a title.'] } }`. See [Errors and validation](/errors/).

## How fields bind

The fields are turned into the JSON the class would deserialize from, so records, constructors, `required` members, and JSON converters work as they do for JSON arguments.

- A field binds to a property by name, case-insensitively, by the C# name or the JSON name.
- `bool`: a checked checkbox sends `on`. `on`, `true`, `True`, and `1` are true. An unchecked checkbox sends nothing, so the property keeps its default.
- Numbers are parsed with the invariant culture.
- Enums take the name of the member, as an `<option>` value.
- Dates, `Guid`, and other types are read from the string the way JSON reads them.
- An empty input is "no value" for anything but a `string`.
- Repeated fields (several checkboxes with one name, `<select multiple>`) bind to arrays and lists.
- A value that cannot be converted fails the call with `INVALID_ARGUMENTS`.

The generated function documents the fields it expects:

```ts
/**
 * C#: `Demo.Api.Actions.TodoActions.AddTodo`
 * @param form form fields: `title`, `priority`, `notes`
 */
```

## Files

A file input binds to an `ActionFile` property, or to `ActionFile[]` and lists for `multiple`. An empty file input is dropped.

```csharp
public sealed class AvatarForm
{
    [Required]
    public ActionFile? Avatar { get; set; }
}

[ServerAction]
public async Task UploadAvatar([FormData] AvatarForm form, CancellationToken cancellationToken)
{
    await using var target = File.Create(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("n")));
    await form.Avatar!.CopyToAsync(target, cancellationToken);
}
```

`ActionFile` has `FileName`, `ContentType`, `Length`, `OpenReadStream()`, and `CopyToAsync(...)`. The file name and content type come from the browser: do not trust the name as a path.

When a form has files, the Next.js server sends the call to the backend as `multipart/form-data`. Set `MaxRequestBodySize` to change the largest body the endpoint accepts. See [Configuration](/configuration/).

## Raw fields

Use `ActionFormData` as the parameter type when binding to a class is not enough:

```csharp
[ServerAction]
public void Save(ActionFormData form)
{
    var title = form.Get("title");          // first value, or null
    var tags = form.GetAll("tag");          // every value
    var attachment = form.GetFile("file");  // first file, or null
    foreach (var name in form.Keys) { ... } // names of the text fields
}
```

React adds hidden fields whose names start with `$ACTION` to the forms it submits. They are dropped before the call reaches the backend.
