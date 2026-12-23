import { createServer } from 'node:http'
import * as work from './src/lib/work.ts'

const operations = work as unknown as Record<string, (arg: never) => unknown>

createServer(async (request, response) => {
  try {
    const chunks: Buffer[] = []
    for await (const chunk of request) chunks.push(chunk)
    const { args } = JSON.parse(Buffer.concat(chunks).toString()) as { args: never[] }
    const result = await operations[request.url!.slice(1)](args[0])
    response.writeHead(200, { 'content-type': 'application/json' }).end(JSON.stringify({ result }))
  } catch (error) {
    console.error(error)
    response.writeHead(500).end()
  }
}).listen(Number(process.env.PORT), '127.0.0.1')
