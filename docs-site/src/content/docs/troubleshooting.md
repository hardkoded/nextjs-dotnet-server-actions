---
title: Troubleshooting
description: The usual causes of the errors you see when a generated function calls the .NET backend.
---

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The backend is not running, or `DOTNET_ACTIONS_URL` is wrong (default `http://localhost:5000`). |
| `INVALID_RESPONSE` | Something other than the endpoint answered: a proxy, a wrong port, or a `RoutePrefix` that does not match `routePrefix`. |
| `INVALID_SECRET` | Outside Development the backend needs `SharedSecret`, and Next.js the same value in `DOTNET_ACTIONS_SECRET`. |
| `ACTION_NOT_FOUND` | The generated files are stale, or the class's assembly is not scanned (`options.AddActionsFromAssemblyOf<T>()`). |
| `UNAUTHORIZED` from a page that is signed in | The authentication middleware or scheme does not read the forwarded cookie. Check `AddAuthentication` and the cookie name. |
| An action with `[Authorize]` fails with `INTERNAL_ERROR` | `builder.Services.AddAuthorization()` is missing. In Development the message says so. |
| A parameter is missing from the TypeScript | Its type is a registered service, so the server provides it. |
| A parameter you wanted injected shows up in the TypeScript | The service is not registered. |
| The TypeScript import fails | The file name follows the class name: `TodoActions` is `todo.ts`. |
| A cookie set by the action never reaches the browser | The function was called while a server component rendered. Next.js sets cookies only in a Server Action or a route handler. |
| The message of an error is hidden in production | Next.js hides thrown errors. Return `ActionState<T>`. See [Errors and validation](/errors/). |
| The app fails at startup with "Two server actions have the id" | Two methods map to the same group and name. Rename one, or set `[ServerAction(Name = ...)]`. |
| CI fails on `generate-server-actions --check` | Regenerate with `dotnet run -- generate-server-actions` and commit the files. |
