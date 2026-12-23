import { remote } from '../../../../lib/remote'

export function GET(request: Request) {
  const params = new URL(request.url).searchParams
  return remote(params.get('mode') === 'lookup' ? 'lookup' : 'mixed', Number(params.get('id')))
}
