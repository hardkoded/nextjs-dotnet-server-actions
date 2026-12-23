---
title: Calling from React
description: Use a generated function in a form, with useActionState, from an event handler, or from a server component.
---

The generated functions are `'use server'` functions, so React and Next.js treat them as Server Actions. Import them from the folder you set as `TypeScriptOutputDirectory`.

## In a form

```tsx
import { signOut } from '@/actions/session'

export function SignOutButton() {
  return (
    <form action={signOut}>
      <button>Sign out</button>
    </form>
  )
}
```

A form action works before JavaScript loads. For a form that shows errors or a result, use `useActionState` with an action that takes `(previous, form)`. See [Forms](/forms/).

## From an event handler

Call it inside a transition, with typed arguments:

```tsx
'use client'
import { useOptimistic, useTransition } from 'react'
import { setTodoDone } from '@/actions/todo'
import type { Todo } from '@/actions/types'

export function TodoCheckbox({ todo }: { todo: Todo }) {
  const [pending, startTransition] = useTransition()
  const [done, setOptimisticDone] = useOptimistic(todo.done)

  return (
    <input
      type="checkbox"
      checked={done}
      disabled={pending}
      onChange={(event) => {
        const next = event.target.checked
        startTransition(async () => {
          setOptimisticDone(next)
          await setTodoDone(todo.id, next)
        })
      }}
    />
  )
}
```

When the action revalidates the page, the response carries the re-rendered page, so `todo` updates in the same round trip.

## From a server component

The functions are plain async functions on the server, so a server component can call one to read data while it renders:

```tsx
import { getTodos } from '@/actions/todo'

export default async function Page() {
  const todos = await getTodos()
  return <ul>{todos.map((todo) => <li key={todo.id}>{todo.title}</li>)}</ul>
}
```

The browser's cookies are still forwarded, so `[Authorize]` and `context.User` work. Cookies the action sets are dropped, because Next.js allows setting cookies only in a Server Action or a route handler.

## Types

Import your records and enums from the generated `types.ts`, and `ActionState` and `ServerActionError` from the runtime:

```ts
import type { Todo, Priority } from '@/actions/types'
import type { ActionState } from '@hardkoded/nextjs-dotnet-server-actions'
```
