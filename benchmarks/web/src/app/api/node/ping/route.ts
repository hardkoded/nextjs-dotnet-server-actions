import { ping } from '../../../../lib/work'

export const dynamic = 'force-dynamic'

export function GET() {
  return Response.json(ping())
}
