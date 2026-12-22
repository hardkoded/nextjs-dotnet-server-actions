'use client'

import { useActionState } from 'react'
import { signIn } from '@/actions/session'

export function SignInForm() {
  // signIn is the C# method SessionActions.SignIn(previous, form).
  const [state, action, pending] = useActionState(signIn, null)
  const errors = state?.fieldErrors?.name

  return (
    <form action={action} className="card">
      <label htmlFor="name">Name</label>
      <input id="name" name="name" autoComplete="nickname" autoFocus aria-invalid={!!errors} aria-describedby="name-error" />
      <p id="name-error" className="error" role="alert">
        {errors?.join(' ') ?? (state && !state.ok ? state.message : '')}
      </p>
      <button disabled={pending}>{pending ? 'Signing in…' : 'Sign in'}</button>
    </form>
  )
}
