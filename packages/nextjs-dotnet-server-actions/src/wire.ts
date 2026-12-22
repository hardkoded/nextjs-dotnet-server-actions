// The parts of the protocol that do not need Next.js, kept apart so that they can be tested.

/** `[name, "text"]` or `[name, {$file: index of the "file" part}]`. */
type FormEntry = [string, string | { $file: number }]

export interface EncodedArgs {
  /** The arguments, with every FormData replaced by `{$form: entries}`. */
  args: unknown[]
  /** The files of the forms, in the order their entries refer to. */
  files: File[]
}

export function encodeArgs(args: unknown[]): EncodedArgs {
  const files: File[] = []
  // Arguments left out at the end are not sent, so that the defaults of the C# method apply.
  const last = args.findLastIndex((arg) => arg !== undefined)
  const encoded = args.slice(0, last + 1).map((arg) => {
    if (!(arg instanceof FormData)) return arg ?? null
    const entries: FormEntry[] = []
    for (const [name, value] of arg.entries()) {
      // React adds its own fields to the forms it submits.
      if (name.startsWith('$ACTION')) continue
      if (typeof value === 'string') {
        entries.push([name, value])
      } else if (value.size > 0 || value.name !== '') {
        // An empty file input is sent by browsers as a nameless, empty file.
        entries.push([name, { $file: files.length }])
        files.push(value)
      }
    }
    return { $form: entries }
  })
  return { args: encoded, files }
}

export function toRequestBody(encoded: EncodedArgs): { body: BodyInit; contentType?: string } {
  const json = JSON.stringify({ args: encoded.args })
  if (encoded.files.length === 0) {
    return { body: json, contentType: 'application/json' }
  }
  // fetch sets the multipart content type, with its boundary.
  const body = new FormData()
  body.set('args', JSON.stringify(encoded.args))
  for (const file of encoded.files) body.append('file', file, file.name)
  return { body }
}

export interface ParsedCookie {
  name: string
  value: string
  path?: string
  domain?: string
  expires?: Date
  maxAge?: number
  secure?: boolean
  httpOnly?: boolean
  sameSite?: 'lax' | 'strict' | 'none'
}

/** Parses a `Set-Cookie` header of the backend, to set the same cookie from Next.js. */
export function parseSetCookie(header: string): ParsedCookie | null {
  const [pair, ...attributes] = header.split(';')
  const separator = pair.indexOf('=')
  if (separator <= 0) return null

  const rawValue = pair.slice(separator + 1).trim()
  let value = rawValue
  try {
    // Next.js encodes the value again when it writes the cookie.
    value = decodeURIComponent(rawValue)
  } catch {
    // Not percent-encoded.
  }

  const cookie: ParsedCookie = { name: pair.slice(0, separator).trim(), value }
  for (const attribute of attributes) {
    const index = attribute.indexOf('=')
    const key = (index < 0 ? attribute : attribute.slice(0, index)).trim().toLowerCase()
    const attributeValue = index < 0 ? '' : attribute.slice(index + 1).trim()
    switch (key) {
      case 'path':
        cookie.path = attributeValue
        break
      case 'domain':
        cookie.domain = attributeValue
        break
      case 'expires': {
        const date = new Date(attributeValue)
        if (!Number.isNaN(date.getTime())) cookie.expires = date
        break
      }
      case 'max-age': {
        const seconds = Number(attributeValue)
        if (Number.isFinite(seconds)) cookie.maxAge = seconds
        break
      }
      case 'secure':
        cookie.secure = true
        break
      case 'httponly':
        cookie.httpOnly = true
        break
      case 'samesite': {
        const sameSite = attributeValue.toLowerCase()
        if (sameSite === 'lax' || sameSite === 'strict' || sameSite === 'none') cookie.sameSite = sameSite
        break
      }
    }
  }
  return cookie
}

export type Effect =
  | { type: 'revalidatePath'; path: string; kind?: 'page' | 'layout' }
  | { type: 'revalidateTag'; tag: string; profile?: string }
  | { type: 'updateTag'; tag: string }
  | { type: 'refresh' }
  | { type: 'redirect'; url: string; kind?: 'push' | 'replace' }

export interface ActionResponse {
  result?: unknown
  error?: { code: string; message: string; fieldErrors?: Record<string, string[]> }
  effects?: Effect[]
}
