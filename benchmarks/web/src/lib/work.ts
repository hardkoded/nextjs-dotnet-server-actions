// The work of every Node implementation: the Next.js routes, the separate Node server and the
// Node Server Actions. Adapted from Morph's TypeScript handlers (MIT, see ../../../LICENSE-morph).
import { setTimeout as delay } from 'node:timers/promises'
import { Pool } from 'pg'

const lookupSQL = 'SELECT id, price, name FROM bench_products WHERE id = $1'
const mixedSQL = 'SELECT id, price, name FROM bench_products WHERE id >= $1 ORDER BY id LIMIT 64'

type Product = { id: number; price: number; name: string }

let pool: Pool | undefined

function db(): Pool {
  return (pool ??= new Pool({ connectionString: process.env.BENCH_DATABASE_URL, max: 16 }))
}

function checkId(id: number): void {
  if (!Number.isInteger(id) || id < 1 || id > 90000) throw new Error('invalid id')
}

export function ping() {
  return { message: 'pong' }
}

export async function lookup(id: number) {
  checkId(id)
  const { rows } = await db().query<Product>({ name: 'bench-product-by-id', text: lookupSQL, values: [id] })
  if (rows.length !== 1) throw new Error('missing product')
  return rows[0]
}

export async function mixed(id: number) {
  checkId(id)
  const { rows } = await db().query<Product>({ name: 'bench-products-from-id', text: mixedSQL, values: [id] })
  if (rows.length !== 64) throw new Error('incomplete products')
  const items = []
  for (const row of rows) {
    if (row.id !== id + items.length || row.price !== row.id % 1000 || row.name !== `item-${row.id}`) {
      throw new Error('invalid product')
    }
    items.push({ id: row.id, name: row.name.toUpperCase(), total: row.price * 3 })
  }
  return { items }
}

export function primes() {
  let count = 0
  for (let n = 2; n <= 20000; n++) {
    let prime = true
    for (let d = 2; d * d <= n; d++) {
      if (n % d === 0) {
        prime = false
        break
      }
    }
    if (prime) count++
  }
  return { count }
}

export async function workflow(mode: string) {
  const query = 5
  const values: number[] = []
  switch (mode) {
    case 'db':
      values.push(await delay(query, 1))
      break
    case 'serial':
      for (let i = 1; i <= 3; i++) values.push(await delay(query, i))
      break
    case 'parallel':
      values.push(...(await Promise.all([1, 2, 3].map((i) => delay(query, i)))))
      break
    case 'api':
      values.push(await delay(40, 1))
      break
    default:
      throw new Error('unknown workflow')
  }
  return { values }
}
