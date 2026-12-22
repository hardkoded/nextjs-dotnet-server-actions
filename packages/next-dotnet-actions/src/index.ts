/**
 * The result of an action that reports expected failures as data instead of throwing.
 * Mirrors `ActionState<T>` of NextDotnet.ServerActions, and is the state of `useActionState`.
 */
export interface ActionState<T = unknown> {
  ok: boolean
  /** The data returned on success. */
  data?: T | null
  /** A message for the user. */
  message?: string | null
  /** A stable error code, set on failure, such as `VALIDATION_FAILED` or `UNAUTHORIZED`. */
  code?: string | null
  /** Validation messages by field name, set on failure. */
  fieldErrors?: Record<string, string[]> | null
}

/**
 * The error thrown by an action that fails without returning an `ActionState`.
 *
 * It is thrown on the Next.js server. In production Next.js hides the message of errors that
 * cross to the browser, so use `ActionState` for the failures the user should read about.
 */
export class ServerActionError extends Error {
  readonly code: string
  readonly status: number
  readonly fieldErrors?: Record<string, string[]>

  constructor(code: string, message: string, status: number, fieldErrors?: Record<string, string[]>) {
    super(message)
    this.name = 'ServerActionError'
    this.code = code
    this.status = status
    this.fieldErrors = fieldErrors
  }
}
