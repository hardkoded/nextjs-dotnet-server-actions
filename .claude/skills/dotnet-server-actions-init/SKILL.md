---
name: dotnet-server-actions-init
description: Set up NextDotnet.ServerActions in a new or existing project, so a Next.js app can call Server Actions written in C#. Starts from what is there, a Next.js frontend, an ASP.NET Core backend, both or neither. Use when asked to add, install, configure or try the library, to connect a Next.js app to a .NET backend with Server Actions, or to start a new app with both. Once a project is set up, use dotnet-server-actions.
---

# Set up Server Actions in .NET

The result is an ASP.NET Core backend with a `[ServerAction]` method, a Next.js app that calls the
TypeScript function generated from it, and a CI check that keeps the two in step. Docs:
https://www.hardkoded.com/nextjs-dotnet-server-actions/quickstart/

## 1. Find what is there

Look before you create anything:

| Half | How to find it |
| --- | --- |
| Frontend | A `package.json` that depends on `next`. |
| Backend | A `.csproj` with `Sdk="Microsoft.NET.Sdk.Web"`. |

- **One half is missing:** it may live in another folder or repository. Ask where it is, or whether
  to create it (step 2). Do not guess when there are several candidates: ask which one.
- **Both exist:** go to step 3.
- **Neither exists:** create both, side by side, in `web/` and `api/`.

Requirements: .NET 8 or later, and Next.js 15 or later with the App Router. **Stop and ask** if the
app uses an older Next.js, has only the Pages Router, or sets `output: 'export'` (a static export
has no server to run Server Actions). Also ask if the two halves are in different repositories: the
backend writes files into the frontend, so both must be checked out together.

If the library is already installed in one half, keep what is there and only add what is missing.

## 2. Create the missing half

Frontend:

```bash
npx create-next-app@latest web --ts --app --src-dir --import-alias "@/*" --use-npm --yes
```

Backend (match `-f` to the installed SDK):

```bash
dotnet new web -n Api -o api -f net10.0
```

The port of a new backend is random. Read it from `api/Properties/launchSettings.json`, and use it
in `DOTNET_ACTIONS_URL` (step 5). If the repository has a solution file, add the project to it.

## 3. Add the packages, at the same version

The two packages are released together and must match. Take the latest version of the NuGet package,
then pin the npm package to it:

```bash
dotnet add api package NextDotnet.ServerActions
dotnet list api package                                             # shows the version it took
npm --prefix web install --save-exact @hardkoded/nextjs-dotnet-server-actions@<that version>
```

Use the package manager of the app (`pnpm-lock.yaml`, `yarn.lock`, `bun.lock`) instead of npm when
it has one. If actions will live in a class library, that project needs the NuGet package too.

## 4. Initialize the backend

Add to the existing `Program.cs`. Do not replace it.

```csharp
using NextDotnet.ServerActions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddServerActions(options =>
{
    // Relative to the backend project folder. Written when the app starts in Development.
    options.TypeScriptOutputDirectory = "../web/src/actions";
    options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"]
        ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
});

var app = builder.Build();

if (app.TryGenerateServerActions(args)) return;  // dotnet run -- generate-server-actions [--check]

// The existing middleware stays here, in its order.

app.MapServerActions();
app.Run();
```

- **The output folder** is `actions` inside the folder that the `@/*` alias of the app points to:
  `web/src/actions` with `src/`, `web/actions` without. It must be empty or not exist yet.
- Call `TryGenerateServerActions` right after `Build()`, before migrations, seeding or anything that
  needs a database, so that generating works in CI. If `Program.cs` returns an exit code elsewhere,
  write `return Environment.ExitCode;`, or `--check` cannot fail the build.
- `MapServerActions` goes **after** `UseAuthentication`, `UseAuthorization` and the other middleware
  that must run for an action, such as `UseRateLimiter`. No CORS is needed: browsers never call the
  backend.
- When the actions are in another assembly than the app, add
  `options.AddActionsFromAssemblyOf<SomeActions>();`.
- `[Authorize]` on an action needs `builder.Services.AddAuthorization()` and an authentication
  scheme that reads the cookie or the `Authorization` header of the browser.

Check an existing backend for these, because each one breaks every call:

| What the backend has | What happens | What to do |
| --- | --- | --- |
| `UseHttpsRedirection()` and an HTTPS port | `INVALID_RESPONSE`, with status 307 in the message: the Next.js server does not follow redirects. | Set `DOTNET_ACTIONS_URL` to the HTTPS origin, which Node.js must trust, or run the `http` launch profile locally. |
| A `FallbackPolicy` that requires a user | `INVALID_RESPONSE`, with status 401 or 302 in the message: signed-out calls are refused before the action runs, even without `[Authorize]`. | Ask the user. `app.MapServerActions().AllowAnonymous()` leaves authorization to the `[Authorize]` of each action, so every action without it becomes public. |

## 5. Configure the Next.js app

In `web/.env.local`, keeping what is already there:

```bash
DOTNET_ACTIONS_URL=http://localhost:5000   # the origin of the backend, with its real port
```

A secret is optional in Development and required everywhere else. If the backend has one, the app
needs the same value in `DOTNET_ACTIONS_SECRET`, or every call is refused. To set one locally:

```bash
secret=$(openssl rand -hex 32)
printf '\nDOTNET_ACTIONS_SECRET=%s\n' "$secret" >> web/.env.local
dotnet user-secrets init --project api
printf '{"ServerActions:SharedSecret":"%s"}' "$secret" | dotnet user-secrets set --project api
```

Check that git ignores `web/.env.local` (`git check-ignore web/.env.local`), and never write the
secret in a committed file. Do not use `AllowCallsWithoutSecret` in its place. Tell the user that
every deployed environment needs the same secret on both sides.

If the app has no `@/*` alias, add it to `compilerOptions` in `tsconfig.json`. Point it at the folder
that holds `actions`:

```json
"paths": { "@/*": ["./src/*"] }
```

Do not change an alias that already exists: import with it, or with a relative path.

## 6. Add a first action and prove the round trip

`api/Actions/GreetingActions.cs`:

```csharp
using NextDotnet.ServerActions;

public static class GreetingActions
{
    [ServerAction]
    public static string Greet(string name) => $"Hello, {name}!";
}
```

Generate the TypeScript:

```bash
dotnet run --project api -- generate-server-actions
```

It writes `greeting.ts` in the output folder. Then add a page, `web/src/app/server-actions-check/page.tsx`
(`web/app/...` without `src/`):

```tsx
'use client'
import { useState, useTransition } from 'react'
import { greet } from '@/actions/greeting'

export default function ServerActionsCheck() {
  const [message, setMessage] = useState('')
  const [pending, startTransition] = useTransition()

  return (
    <button
      disabled={pending}
      onClick={() => startTransition(async () => setMessage(await greet('Ada')))}
    >
      {message || 'Say hello'}
    </button>
  )
}
```

Run both (`dotnet run --project api`, and `npm --prefix web run dev`), open
http://localhost:3000/server-actions-check and click the button. It must show `Hello, Ada!`. Then
typecheck the app (`npx tsc --noEmit` in `web/`). If an existing app protects its pages with a
`proxy.ts` or `middleware.ts`, sign in first. Stop the servers you started.

If it fails:

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The backend is not running, or `DOTNET_ACTIONS_URL` has the wrong port. |
| `INVALID_SECRET` | The two sides have different secrets, or only the backend has one. Restart both after a change. |
| `INVALID_RESPONSE` | Something else answered: an HTTPS redirect, a fallback policy, another app on that port. |
| `ACTION_NOT_FOUND` | The class is in an assembly that is not scanned. See step 4. |

Once it works, ask the user whether to keep the page and the greeting action. To remove them,
delete the page and the C# class, then generate again.

## 7. Check the generated files in CI

Commit the generated files: the Next.js build then needs no .NET SDK. Add this command to the CI of
the repository, after the .NET SDK is set up. It exits with 1 when a file is out of date:

```bash
dotnet run --project api -- generate-server-actions --check
```

With GitHub Actions and no CI yet, `.github/workflows/server-actions.yml`:

```yaml
name: Server actions
on:
  push:
    branches: [main]
  pull_request:
jobs:
  check:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: 10.0.x
      - run: dotnet run --project api -- generate-server-actions --check
```

Match the SDK version and the branch to the project. If a formatter such as Prettier runs on the
app, add the actions folder to its ignore file, or the check fails after it rewrites a file.

## 8. Hand off

Copy the skill that teaches how to write and call actions into the project, if it is not there:

```bash
mkdir -p .claude/skills/dotnet-server-actions
curl -fsSL https://raw.githubusercontent.com/hardkoded/nextjs-dotnet-server-actions/main/.claude/skills/dotnet-server-actions/SKILL.md \
  -o .claude/skills/dotnet-server-actions/SKILL.md
```

Tell the user what you created and changed, how to run both halves, and what is left to do: the
secret of each deployed environment, at least. Then use `dotnet-server-actions` for the actions.
