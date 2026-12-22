'use client'

import { useOptimistic, useState, useTransition } from 'react'
import { deleteTodo, setTodoDone } from '@/actions/todo'
import type { Todo } from '@/actions/types'

export function TodoItem({ todo }: { todo: Todo }) {
  const [pending, startTransition] = useTransition()
  const [done, setOptimisticDone] = useOptimistic(todo.done)
  const [error, setError] = useState<string | null>(null)

  // C# methods called from event handlers, with plain typed arguments.
  function toggle(next: boolean) {
    startTransition(async () => {
      setOptimisticDone(next)
      setError(null)
      try {
        await setTodoDone(todo.id, next)
      } catch {
        setError('Could not update this todo.')
      }
    })
  }

  function remove() {
    startTransition(async () => {
      try {
        await deleteTodo(todo.id)
      } catch {
        setError('Could not delete this todo.')
      }
    })
  }

  return (
    <li className={done ? 'todo done' : 'todo'} aria-busy={pending}>
      <input
        type="checkbox"
        checked={done}
        onChange={(event) => toggle(event.target.checked)}
        aria-label={`Mark “${todo.title}” as ${done ? 'not done' : 'done'}`}
      />
      <div className="grow">
        <span className="title">{todo.title}</span>
        {todo.notes && <span className="notes">{todo.notes}</span>}
        {error && <span className="error">{error}</span>}
      </div>
      <span className={`badge ${todo.priority.toLowerCase()}`}>{todo.priority}</span>
      <button className="ghost" onClick={remove} disabled={pending} aria-label={`Delete “${todo.title}”`}>
        Delete
      </button>
    </li>
  )
}
