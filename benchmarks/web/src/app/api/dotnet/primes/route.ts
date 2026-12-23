import { primes } from '../../../../actions-dotnet/bench'

export const dynamic = 'force-dynamic'

export async function GET() {
  return Response.json(await primes())
}
