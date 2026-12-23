import { remote } from '../../../../lib/remote'

export const dynamic = 'force-dynamic'

export function GET() {
  return remote('primes')
}
