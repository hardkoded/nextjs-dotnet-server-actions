// A plain fetch to the separate Node server, with the request shape of the library and nothing else.
export async function remote(name: string, ...args: unknown[]): Promise<Response> {
  const response = await fetch(`${process.env.BENCH_REMOTE_URL}/${name}`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ args }),
    cache: 'no-store',
  })
  const { result } = (await response.json()) as { result: unknown }
  return Response.json(result)
}
