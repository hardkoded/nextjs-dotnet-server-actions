import { remote } from '../../../../lib/remote'

export function GET(request: Request) {
  return remote('workflow', new URL(request.url).searchParams.get('mode') ?? '')
}
