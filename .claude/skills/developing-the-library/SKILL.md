---
name: developing-the-library
description: Work on the NextDotnet.ServerActions library itself in this repository - the ASP.NET Core endpoint, the form binder, the TypeScript generator, the next-dotnet-actions npm runtime, their tests, the demo, and releases. Use when changing anything under src/, packages/ or tests/, when changing the wire protocol, or when running or verifying the demo.
---

# Developing NextDotnet.ServerActions

## Layout

| Path | What |
| --- | --- |
| `src/NextDotnet.ServerActions` | The NuGet package (net8.0 and net10.0). |
| `packages/next-dotnet-actions` | The npm runtime the generated code imports. |
| `tests/NextDotnet.ServerActions.Tests` | xUnit tests against an in-memory server. |
| `demo/api`, `demo/web` | ASP.NET Core backend and Next.js app that use both. |
| `docs/protocol.md` | The contract between the two halves. |

Inside the library:

- `ServerActionRegistry.cs` finds `[ServerAction]` methods and decides where each parameter comes from.
- `ServerActionEndpoint.cs` handles a call: secret, authorization, binding, validation, invocation, response.
- `FormBinder.cs` turns FormData strings into the JSON the target type deserializes from.
- `TypeScriptGenerator.cs` writes the `'use server'` files and `types.ts`.
- `ServerActionContext.cs` records the effects.

In the runtime, `src/wire.ts` holds everything that does not need Next.js (so it is unit tested) and
`src/server.ts` is `callAction`, which uses `next/headers`, `next/cache` and `next/navigation`.

## Commands

```bash
dotnet test                                                     # .NET tests
npm install && npm test                                         # builds the runtime, runs its tests
dotnet run --project demo/api -- generate-server-actions        # regenerate demo/web/src/actions
dotnet run --project demo/api -- generate-server-actions --check
npm run build -w demo-web                                       # typechecks and builds the demo
```

Run the demo with two terminals: `dotnet run --project demo/api` (port 5000) and
`npm run dev -w demo-web` (port 3000). After changing `packages/next-dotnet-actions/src`, run
`npm run build` before the demo sees it.

## Rules

- **The two halves change together.** A change to the request, the response or the effects touches
  `ServerActionEndpoint.cs`, `packages/next-dotnet-actions/src`, `docs/protocol.md` and the tests of both.
- **Generator output is covered by tests and by the demo.** After changing `TypeScriptGenerator.cs`,
  regenerate the demo actions and commit them; CI fails on stale files.
- **Add a test for every behaviour**: `ServerActionsTests.cs` for the backend and the generator,
  `test/wire.test.js` for the runtime.
- **Verify in a browser** before calling a change to the request path done: sign in, add a todo with
  an empty title (validation), add one, toggle it, clear completed, sign out.
- Warnings are errors in the library, and public members need XML docs.
- Do not put model or tool names in commits or code.

## Releasing

`.github/workflows/publish.yml` publishes the NuGet package with nuget.org trusted publishing when a
GitHub release is published (the tag, without `v`, is the version) or when run by hand. It needs
the `NUGET_USER` secret: the nuget.org profile name. The npm package is not published by CI.
