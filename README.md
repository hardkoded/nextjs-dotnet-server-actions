# NextDotnet.ServerActions

[Next.js Server Actions](https://nextjs.org/docs/app/guides/server-actions), written in C#.

Documentation: https://www.hardkoded.com/nextjs-dotnet-server-actions/

Mark a method with `[ServerAction]` and call it from React as a typed async function: in a
`<form action>`, with `useActionState`, from an event handler, or from a server component.

```csharp
[Authorize]
public sealed class TodoActions(TodoStore store, ServerActionContext context)
{
    [ServerAction]
    public ActionState<Todo> AddTodo(ActionState<Todo>? previous, [FormData] AddTodoForm form)
    {
        var todo = store.Add(context.User.Identity!.Name!, form.Title!, form.Priority);
        context.RevalidatePath("/");
        return ActionState.Success(todo, "Added.");
    }
}
```

```tsx
'use client'
import { useActionState } from 'react'
import { addTodo } from '@/actions/todo' // generated from the C# above

export function AddTodoForm() {
  const [state, action, pending] = useActionState(addTodo, null)
  return (
    <form action={action}>
      <input name="title" />
      <p>{state?.fieldErrors?.title}</p>
      <button disabled={pending}>Add</button>
    </form>
  )
}
```

![The demo app](docs/demo.png)

## How it works

```
browser ──Server Action──▶ Next.js server ──POST /_server-actions/todo/addTodo──▶ ASP.NET Core
```

1. The backend finds the `[ServerAction]` methods and writes a `'use server'` TypeScript file per
   class, with a typed function per method, plus a `types.ts` with your records and enums.
2. Those functions are real Server Actions, so everything React and Next.js do with one still
   applies: progressive enhancement of forms, pending states, the CSRF check, one round trip that
   returns the result and the re-rendered page.
3. Each function forwards its arguments to the backend with the cookies of the browser request.
4. The response carries the result and what the method asked for: `revalidatePath`,
   `revalidateTag`, `updateTag`, `refresh`, `redirect`, and cookies. The Next.js server applies them.

The idea of generating the client from the backend code comes from
[Morph](https://github.com/morphtools/morph), which does it for Go route handlers.

## Getting started

A coding agent can do these steps for you, with the
[`dotnet-server-actions-init`](.claude/skills/dotnet-server-actions-init/SKILL.md) skill.

### Backend

```bash
dotnet add package NextDotnet.ServerActions
```

```csharp
using NextDotnet.ServerActions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServerActions(options =>
{
    options.TypeScriptOutputDirectory = "../web/src/actions";  // written on start, in Development
    options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"];
});

var app = builder.Build();

if (app.TryGenerateServerActions(args)) return;  // dotnet run -- generate-server-actions [--check]

app.MapServerActions();
app.Run();
```

### Next.js

```bash
npm install @hardkoded/nextjs-dotnet-server-actions
```

| Variable | |
| --- | --- |
| `DOTNET_ACTIONS_URL` | Origin of the backend. Default `http://localhost:5000`. |
| `DOTNET_ACTIONS_SECRET` | Same value as `SharedSecret`. Required outside Development. |

Then import the generated functions. Commit the generated files, and run
`dotnet run -- generate-server-actions --check` in CI to catch stale ones.

## Writing actions

**Naming.** `TodoActions.SetTodoDone` becomes `setTodoDone` in `todo.ts`. Override with
`[ServerActionGroup("todos")]` and `[ServerAction(Name = "toggle")]`.

**Parameters.** `ServerActionContext`, `HttpContext`, `CancellationToken` and registered services
are provided by the server. Everything else is sent by the caller as JSON and appears in the
TypeScript signature. Classes are created per call with constructor injection; static methods work too.

**Forms.** A parameter marked `[FormData]` receives the `FormData` of a form, bound to a class by
field name with conversions for numbers, booleans, checkboxes, enums, dates, repeated fields and
files (`ActionFile`). Use `ActionFormData` to read the raw fields.

**Validation and errors.** DataAnnotations on class arguments are checked before the method runs.
If the method returns `ActionState<T>`, validation errors, `[Authorize]` failures and
`ServerActionException` come back as `{ ok: false, code, message, fieldErrors }`, ready for
`useActionState`. Otherwise the call throws a `ServerActionError`; Next.js hides the message of
thrown errors in production, so prefer `ActionState<T>` for what the user should read.

**Next.js from C#.**

```csharp
context.RevalidatePath("/posts");
context.UpdateTag("post-1");
await context.HttpContext.SignInAsync(principal);   // the auth cookie is set in the browser
context.Redirect("/posts/1");                       // stops the method, like redirect() does
```

**Types.** Numbers become `number`; `Guid`, dates and `TimeSpan` become `string`; enums become
string unions; collections become arrays; dictionaries become `Record<string, V>`; nullable
becomes `| null`. A `long` is a `number` in TypeScript, exact only up to 2^53.

## Security

- **Authorize in the action.** Use `[Authorize]` and `context.User`. ASP.NET Core authentication
  works as usual, because the browser's cookies and `Authorization` header are forwarded.
- **The backend endpoint is for the Next.js server only.** Outside Development it refuses calls
  without the shared secret. Keep the backend off the public internet where you can.
- Next.js applies its own Server Action protections (origin check, action ids) on the browser side.
- Unexpected exceptions are logged and answered with a generic error outside Development.

## Repository

| Path | |
| --- | --- |
| `src/NextDotnet.ServerActions` | The .NET library (net8.0, net10.0). |
| `packages/nextjs-dotnet-server-actions` | The npm runtime used by the generated code. |
| `demo/api`, `demo/web` | A todo app that uses the published packages: cookie sign-in, forms, optimistic updates. |
| `tests` | Tests of the endpoint, the binder and the generator. |
| `docs/protocol.md` | The wire protocol. |
| `docs-site` | The documentation site. |
| `vercel.json`, `demo/api/Dockerfile` | Deployment of the demo to Vercel. |
| `infra/azure`, `demo/web/Dockerfile` | Deployment of the demo to Azure. |
| `azine.json` | Deployment of the demo to Azure with azine, with both Dockerfiles. |
| `.claude/skills/` | The skills for agents that set up and use the library. |
| `AGENTS.md` | The guide for agents that work on this repository. |

### Run the demo

```bash
npm install --prefix demo/web
```

```bash
dotnet run --project demo/api
```

```bash
npm run dev --prefix demo/web
```

Open http://localhost:3000.

### Deploy

`vercel.json` deploys the demo to Vercel as two services: the Next.js app, and the backend as a
private container. See [docs/deploying-to-vercel.md](docs/deploying-to-vercel.md). To deploy your own
app with a coding agent, use the
[`dotnet-server-actions-deploy-vercel`](.claude/skills/dotnet-server-actions-deploy-vercel/SKILL.md) skill.

`infra/azure` deploys the demo to Azure Container Apps, with the backend on internal ingress. See
[docs/deploying-to-azure.md](docs/deploying-to-azure.md). To deploy your own app with a coding agent,
use the [`dotnet-server-actions-deploy-azure`](.claude/skills/dotnet-server-actions-deploy-azure/SKILL.md) skill.

`azine.json` deploys the same setup with [azine](https://azine.dev), without Bicep. See
[docs/deploying-to-azine.md](docs/deploying-to-azine.md). To deploy your own app with a coding agent,
use the [`dotnet-server-actions-deploy-azine`](.claude/skills/dotnet-server-actions-deploy-azine/SKILL.md) skill.

### Test

```bash
dotnet test
```

```bash
npm install && npm test
```

## For coding agents

- **Setting up the library:** the skill in `.claude/skills/dotnet-server-actions-init` teaches an
  agent to add it to a Next.js app and an ASP.NET Core backend, creating the half that is missing.
  Copy that folder into your project, or into `~/.claude/skills` to start from an empty folder.
- **Using the library:** the skill in `.claude/skills/dotnet-server-actions` teaches an agent how to
  write and call actions, and the ones in `.claude/skills/dotnet-server-actions-deploy-vercel`,
  `.claude/skills/dotnet-server-actions-deploy-azure` and
  `.claude/skills/dotnet-server-actions-deploy-azine` how to deploy the app to Vercel, to Azure, or to
  Azure with azine.
  Copy those folders into an app that uses the library.
- **Working on this repository:** `AGENTS.md`.

## License

MIT
