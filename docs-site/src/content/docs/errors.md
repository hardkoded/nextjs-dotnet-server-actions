---
title: Errors and validation
description: Report expected failures as ActionState, validate with DataAnnotations, and throw ServerActionException with a code the client can read.
---

An action fails in one of two ways, and the return type decides which.

| The method returns | An expected failure | An unexpected exception |
| --- | --- | --- |
| `ActionState<T>` | A failed state, `{ ok: false, code, message, fieldErrors }`. | A thrown `ServerActionError`. |
| Anything else | A thrown `ServerActionError`. | A thrown `ServerActionError`. |

Expected failures are validation errors, `[Authorize]` failures, unreadable arguments, and `ServerActionException`.

:::note
Next.js hides the message of errors thrown by a Server Action in production builds. Return `ActionState<T>` for every failure the user should read about.
:::

## ActionState

```csharp
[ServerAction]
public static async Task<ActionState<string>> SignIn(
    ActionState<string>? previous, [FormData] SignInForm form, ServerActionContext context)
{
    var name = form.Name!.Trim();
    if (name.Equals("admin", StringComparison.OrdinalIgnoreCase))
    {
        return ActionState.Failure<string>("That name is taken.", fieldErrors: new Dictionary<string, string[]>
        {
            ["name"] = ["Pick another name."],
        });
    }

    // ...
    return ActionState.Success(name);
}
```

| Member | |
| --- | --- |
| `Ok` | Whether the action succeeded. |
| `Data` | The data returned on success. |
| `Message` | A message for the user. |
| `Code` | A stable error code, set on failure. |
| `FieldErrors` | Validation messages by field name, in camelCase. |

`ActionState.Success(data, message?)` and `ActionState.Failure<T>(message, code = "ERROR", fieldErrors?)` create them. In TypeScript the same shape is `ActionState<T>` from `@hardkoded/nextjs-dotnet-server-actions`.

## Validation

DataAnnotations on a class argument (a `[FormData]` class, or a class sent as JSON) are checked before the method runs, with every property validated. Strings, primitives, and collections are not validated.

When an argument is invalid the method does not run, and the caller gets:

| Field | Value |
| --- | --- |
| `code` | `VALIDATION_FAILED` |
| `message` | `Check the highlighted fields.` |
| `fieldErrors` | The messages by property name, in camelCase: `{ title: ['Enter a title.'] }`. |

The status to the Next.js server is 422.

## ServerActionException

Throw it for a failure whose code and message the caller should see:

```csharp
var todo = store.SetDone(User, id, done)
    ?? throw new ServerActionException("That todo no longer exists.", "TODO_NOT_FOUND", StatusCodes.Status404NotFound);
```

The constructor takes `message`, `code` (default `ERROR`), `statusCode` (default 400), and `fieldErrors`. The code and message are sent as they are. The code is what the client should branch on.

In an action that returns `ActionState<T>`, the exception becomes a failed state, unless its status is 404 or 500: those are always thrown as errors.

## Unexpected exceptions

Any other exception is logged and answered with `INTERNAL_ERROR` and status 500. Outside Development the message is replaced with `The action failed.`, so no details leave the backend. This is a thrown `ServerActionError` even when the method returns `ActionState<T>`.

## ServerActionError in TypeScript

A failure that is not returned as a state is thrown on the Next.js server as a `ServerActionError`:

```ts
import { ServerActionError } from '@hardkoded/nextjs-dotnet-server-actions'

try {
  await setTodoDone(id, true)
} catch (error) {
  if (error instanceof ServerActionError && error.code === 'TODO_NOT_FOUND') {
    // ...
  }
  throw error
}
```

It has `code`, `message`, `status`, and `fieldErrors`. The `instanceof` check works where the error is thrown, on the Next.js server, for example in a server component. In the browser, Next.js passes on only a generic error in production.

## Error codes

| Code | Status | When |
| --- | --- | --- |
| `ERROR` | 400 | The default code of `ActionState.Failure` and `ServerActionException`. |
| `INVALID_ARGUMENTS` | 400 | The arguments could not be read or converted. |
| `UNAUTHORIZED` | 401 | `[Authorize]` and the caller is not signed in. |
| `INVALID_SECRET` | 401 | The shared secret is missing or wrong. |
| `FORBIDDEN` | 403 | `[Authorize]` and the caller is signed in but not allowed. |
| `ACTION_NOT_FOUND` | 404 | No action has that id. The generated files are probably stale. |
| `VALIDATION_FAILED` | 422 | DataAnnotations failed. |
| `INTERNAL_ERROR` | 500 | An unexpected exception. |
| `INVALID_SECRET` | 500 | The backend has no `SharedSecret` outside Development. |
| `BACKEND_UNREACHABLE` | 502 | Thrown by the runtime: the backend could not be reached. |
| `INVALID_RESPONSE` | 502 | Thrown by the runtime: the backend did not answer with JSON. |

The constants are in `ServerActionErrorCodes`. An action that returns `ActionState<T>` gets every failure as a state except `INVALID_SECRET`, a failure with status 404 or 500, and the two codes the runtime throws.
