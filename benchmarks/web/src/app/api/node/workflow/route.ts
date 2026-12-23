import { workflow } from '../../../../lib/work'

export async function GET(request: Request) {
  return Response.json(await workflow(new URL(request.url).searchParams.get('mode') ?? ''))
}
