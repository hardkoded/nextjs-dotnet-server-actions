---
title: JavaScript runtime
description: The exports of @hardkoded/nextjs-dotnet-server-actions, the npm package the generated functions import.
---

`@hardkoded/nextjs-dotnet-server-actions` is the Next.js half. The generated functions import it, so most apps only install it and read the types.

```bash
npm install @hardkoded/nextjs-dotnet-server-actions
```

It needs Next.js 15 or later. Keep it on the same version as the `NextDotnet.ServerActions` NuGet package.

## `@hardkoded/nextjs-dotnet-server-actions`

Safe to import anywhere, including client components.

### ActionState

```ts
interface ActionState<T = unknown> {
  ok: boolean
  data?: T | null
  message?: string | null
  code?: string | null
  fieldErrors?: Record<string, string[]> | null
}
```

The result of an action that reports expected failures as data. It mirrors `ActionState<T>` in C#, and is the state of `useActionState`. See [Errors and validation](/errors/).

### ServerActionError

```ts
class ServerActionError extends Error {
  readonly code: string
  readonly status: number
  readonly fieldErrors?: Record<string, string[]>
}
```

Thrown on the Next.js server by an action that fails without returning an `ActionState`, and by the runtime itself with `BACKEND_UNREACHABLE` or `INVALID_RESPONSE`. In production Next.js hides its message from the browser.

## `@hardkoded/nextjs-dotnet-server-actions/server`

Uses `next/headers`, `next/cache`, and `next/navigation`, so it runs only on the Next.js server.

### callAction

```ts
function callAction<T>(id: string, args: unknown[]): Promise<T>
```

Runs an action of the backend. The generated functions call it; there is rarely a reason to call it by hand.

1. Posts the arguments to `{url}{routePrefix}/{id}`, with the forwarded headers of the browser request and the shared secret. A `FormData` argument is encoded as described in the [wire protocol](/protocol/), and files make the body multipart.
2. Sets every cookie of the response with `cookies().set(...)`.
3. Throws a `ServerActionError` when the response is an error.
4. Applies the effects: `revalidatePath`, `revalidateTag`, `updateTag`, and `refresh` in order, then `redirect`.
5. Returns the result.

### configureServerActions

```ts
function configureServerActions(value: ServerActionsConfig): void

interface ServerActionsConfig {
  url?: string
  secret?: string
  routePrefix?: string
  forwardHeaders?: string[]
}
```

Overrides the configuration read from the environment. Call it from `instrumentation.ts`. See [Configuration](/configuration/).

## Environment variables

| Variable | Default | |
| --- | --- | --- |
| `DOTNET_ACTIONS_URL` | `http://localhost:5000` | The origin of the backend. |
| `DOTNET_ACTIONS_SECRET` | None | The secret shared with the backend. |
