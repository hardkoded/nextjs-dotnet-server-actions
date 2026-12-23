import { lookup, mixed } from '../../../../lib/work'

export async function GET(request: Request) {
  const params = new URL(request.url).searchParams
  const id = Number(params.get('id'))
  return Response.json(params.get('mode') === 'lookup' ? await lookup(id) : await mixed(id))
}
