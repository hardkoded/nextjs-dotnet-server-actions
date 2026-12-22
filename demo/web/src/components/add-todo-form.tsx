'use client'

import { useActionState } from 'react'
import { addTodo } from '@/actions/todo'

export function AddTodoForm() {
  // addTodo is the C# method TodoActions.AddTodo(previous, form). Its ActionState carries the
  // validation errors of the [Required] and [StringLength] attributes of AddTodoForm.
  const [state, action, pending] = useActionState(addTodo, null)
  const errors = state?.fieldErrors

  return (
    <form action={action} className="card">
      <div className="row">
        <div className="grow">
          <label htmlFor="title">What needs doing?</label>
          <input id="title" name="title" placeholder="Write the release notes" aria-invalid={!!errors?.title} />
        </div>
        <div>
          <label htmlFor="priority">Priority</label>
          <select id="priority" name="priority" defaultValue="Normal">
            <option>Low</option>
            <option>Normal</option>
            <option>High</option>
          </select>
        </div>
      </div>
      <label htmlFor="notes">Notes (optional)</label>
      <input id="notes" name="notes" aria-invalid={!!errors?.notes} />
      <div className="row end">
        <p className={state?.ok ? 'success' : 'error'} role="status">
          {errors ? Object.values(errors).flat().join(' ') : state?.message}
        </p>
        <button disabled={pending}>{pending ? 'Adding…' : 'Add todo'}</button>
      </div>
    </form>
  )
}
