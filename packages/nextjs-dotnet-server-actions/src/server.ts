import * as cache from 'next/cache'
import { cookies, headers } from 'next/headers'
import { redirect, RedirectType } from 'next/navigation'
import { ServerActionError } from './index.js'
import { encodeArgs, parseSetCookie, toRequestBody, type ActionResponse, type Effect } from './wire.js'

export interface ServerActionsConfig {
  /** The origin of the .NET backend. Defaults to `DOTNET_ACTIONS_URL`, then `http://localhost:5000`. */
  url?: string
  /** The secret shared with the backend. Defaults to `DOTNET_ACTIONS_SECRET`. */
  secret?: string
  /** The path of the actions in the backend. Defaults to `/_server-actions`. */
  routePrefix?: string
  /** The headers of the browser request that are sent to the backend. */
  forwardHeaders?: string[]
}

let config: ServerActionsConfig = {}

/** Overrides the configuration read from the environment. Call it from `instrumentation.ts`. */
export function configureServerActions(value: ServerActionsConfig): void {
  config = { ...config, ...value }
}

const defaultForwardHeaders = ['cookie', 'authorization', 'accept-language', 'user-agent', 'x-forwarded-for']

/**
 * Runs an action of the .NET backend. The generated `'use server'` functions call it; there is
 * rarely a reason to call it by hand.
 *
 * It sends the cookies of the browser request, and once the action returns it sets the cookies
 * the backend set and applies what the action asked for: revalidation, refresh and redirect.
 */
export async function callAction<T>(id: string, args: unknown[]): Promise<T> {
  const origin = (config.url ?? process.env.DOTNET_ACTIONS_URL ?? 'http://localhost:5000').replace(/\/$/, '')
  const prefix = config.routePrefix ?? '/_server-actions'
  const secret = config.secret ?? process.env.DOTNET_ACTIONS_SECRET

  const incoming = await headers()
  const requestHeaders = new Headers()
  for (const name of config.forwardHeaders ?? defaultForwardHeaders) {
    const value = incoming.get(name)
    if (value) requestHeaders.set(name, value)
  }
  if (secret) requestHeaders.set('x-server-actions-secret', secret)

  const { body, contentType } = toRequestBody(encodeArgs(args))
  if (contentType) requestHeaders.set('content-type', contentType)

  let response: Response
  try {
    response = await fetch(`${origin}${prefix}/${id}`, {
      method: 'POST',
      headers: requestHeaders,
      body,
      cache: 'no-store',
      redirect: 'manual',
    })
  } catch (cause) {
    throw new ServerActionError(
      'BACKEND_UNREACHABLE',
      `The .NET backend at ${origin} could not be reached to run '${id}'. Is it running, and is DOTNET_ACTIONS_URL right?`,
      502,
    )
  }

  let payload: ActionResponse
  try {
    payload = (await response.json()) as ActionResponse
  } catch {
    throw new ServerActionError('INVALID_RESPONSE', `The .NET backend answered '${id}' with status ${response.status} and no JSON.`, 502)
  }

  await relayCookies(response)

  if (payload.error) {
    const { code, message, fieldErrors } = payload.error
    throw new ServerActionError(code, message, response.status, fieldErrors)
  }

  // A redirect throws, so it goes last.
  const effects = payload.effects ?? []
  for (const effect of effects) {
    if (effect.type !== 'redirect') applyEffect(effect)
  }
  for (const effect of effects) {
    if (effect.type === 'redirect') {
      redirect(effect.url, effect.kind === 'replace' ? RedirectType.replace : RedirectType.push)
    }
  }

  return payload.result as T
}

async function relayCookies(response: Response): Promise<void> {
  const setCookies = response.headers.getSetCookie()
  if (setCookies.length === 0) return

  const store = await cookies()
  for (const header of setCookies) {
    const cookie = parseSetCookie(header)
    if (!cookie) continue
    try {
      store.set(cookie)
    } catch {
      // Cookies can only be set while an action or a route handler runs. A generated function
      // called while a page renders can read, but what it sets is dropped.
      console.warn(`[nextjs-dotnet-server-actions] The cookie '${cookie.name}' was not set: this call was not made from a Server Action.`)
    }
  }
}

type Cache = typeof cache & {
  // Since Next.js 16.
  updateTag?: (tag: string) => void
  refresh?: () => void
  revalidateTag: (tag: string, profile?: string) => void
}

function applyEffect(effect: Exclude<Effect, { type: 'redirect' }>): void {
  const next = cache as Cache
  switch (effect.type) {
    case 'revalidatePath':
      next.revalidatePath(effect.path, effect.kind)
      break
    case 'revalidateTag':
      next.revalidateTag(effect.tag, effect.profile ?? 'max')
      break
    case 'updateTag':
      // Before Next.js 16, revalidateTag was what expired a tag immediately.
      if (next.updateTag) next.updateTag(effect.tag)
      else next.revalidateTag(effect.tag)
      break
    case 'refresh':
      if (next.refresh) next.refresh()
      else console.warn('[nextjs-dotnet-server-actions] refresh() needs Next.js 16.')
      break
  }
}
