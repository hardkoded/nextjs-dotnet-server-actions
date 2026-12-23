// Turns results/results.json into the Benchmarks page of the docs site and its charts.
// run.sh calls it; `node benchmarks/report.mjs` regenerates them from the saved results.
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs'

const root = new URL('..', import.meta.url)
const data = JSON.parse(readFileSync(new URL('benchmarks/results/results.json', root), 'utf8'))

const WORKLOADS = {
  ping: ['ping', 'No work: the fixed cost of a call'],
  lookup: ['lookup', 'One PostgreSQL row by primary key'],
  mixed: ['mixed', '64 rows, validated and transformed'],
  primes: ['primes', 'CPU only: the primes up to 20,000'],
  db: ['simulated query', 'One 5 ms wait'],
  serial: ['sequential queries', 'Three 5 ms waits, one after the other'],
  parallel: ['parallel queries', 'Three 5 ms waits at once'],
  api: ['external API', 'One 40 ms wait'],
}
const ROUTES = ['node', 'go', 'dotnet', 'remote', 'direct']
const ACTIONS = ['action-node', 'action-dotnet']
const label = (implementation) => data.implementations[implementation]

const runs = (implementation, workload) =>
  data.runs
    .filter((r) => r.implementation === implementation && r.workload === workload)
    .sort((a, b) => a.round - b.round)

const rounds = runs('node', 'ping').length
if (rounds === 0 || data.runs.length !== rounds * (ROUTES.length * 8 + ACTIONS.length * 2)) {
  throw new Error('results.json does not hold a complete run.')
}

const median = (values) => {
  const sorted = values.toSorted((a, b) => a - b)
  const middle = sorted.length >> 1
  return sorted.length % 2 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2
}
const of = (implementation, workload, metric) => median(runs(implementation, workload).map((r) => r[metric]))

// Two-sided 95% Student t, by degrees of freedom.
const T = [12.706, 4.303, 3.182, 2.776, 2.571, 2.447, 2.365, 2.306, 2.262, 2.228, 2.201, 2.179, 2.16, 2.145, 2.131, 2.12, 2.11, 2.101, 2.093, 2.086]

/** The ratio a / b within each round: the geometric mean and its 95% interval. */
function paired(a, b, workload, metric = 'rps') {
  const other = runs(b, workload)
  const logs = runs(a, workload).map((r, i) => Math.log(r[metric] / other[i][metric]))
  const mean = logs.reduce((sum, x) => sum + x, 0) / logs.length
  const degrees = logs.length - 1
  const half =
    degrees === 0 ? 0 : (T[degrees - 1] ?? 1.96) * Math.sqrt(logs.reduce((sum, x) => sum + (x - mean) ** 2, 0) / degrees / logs.length)
  return { ratio: Math.exp(mean), low: Math.exp(mean - half), high: Math.exp(mean + half) }
}

const integer = (n) => Math.round(n).toLocaleString('en-US')
const times = (p) => `${p.ratio.toFixed(2)}× (${p.low.toFixed(2)} to ${p.high.toFixed(2)})`
const range = (implementation, workload) => {
  const values = runs(implementation, workload).map((r) => r.rps)
  return `${integer(median(values))} (${integer(Math.min(...values))} to ${integer(Math.max(...values))})`
}
const ms = (n) => n.toFixed(n < 100 ? 1 : 0)

function measurements(implementations, workload) {
  return [
    '| Implementation | Requests/s (range) | p50 ms | p95 ms | p99 ms | CPU ms/request | Memory MiB |',
    '| --- | ---: | ---: | ---: | ---: | ---: | ---: |',
    ...implementations.map(
      (i) =>
        `| ${label(i)} | ${range(i, workload)} | ${ms(of(i, workload, 'p50Ms'))} | ${ms(of(i, workload, 'p95Ms'))} | ${ms(of(i, workload, 'p99Ms'))} | ${of(i, workload, 'cpuMsPerRequest').toFixed(3)} | ${integer(of(i, workload, 'medianRssMiB'))} |`,
    ),
  ]
}

/** Horizontal bars of the median requests per second, one group per workload, each on its own scale. */
function chart(implementations, workloads, title) {
  const colors = { node: '#3a5fcd', go: '#0097bd', dotnet: '#7b3fd1', remote: '#8a8f98', direct: '#2e9e6b', 'action-node': '#3a5fcd', 'action-dotnet': '#7b3fd1' }
  const out = []
  let y = 56
  for (const workload of workloads) {
    out.push(`<text x="24" y="${y}" font-size="15" font-weight="600">${WORKLOADS[workload][0]}</text>`)
    y += 12
    const max = Math.max(...implementations.map((i) => of(i, workload, 'rps')))
    for (const i of implementations) {
      const value = of(i, workload, 'rps')
      const width = (440 * value) / max
      out.push(
        `<text x="24" y="${y + 12}" font-size="13">${label(i)}</text>`,
        `<rect x="200" y="${y + 2}" width="${width.toFixed(1)}" height="13" rx="3" fill="${colors[i]}"/>`,
        `<text x="${(208 + width).toFixed(1)}" y="${y + 13}" font-size="12">${integer(value)}</text>`,
      )
      y += 19
    }
    y += 26
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 720 ${y}" role="img" aria-label="${title}">
<rect width="720" height="${y}" rx="12" fill="#ffffff" stroke="#e5e5e5"/>
<g fill="#111111" font-family="system-ui,sans-serif">
<text x="24" y="30" font-size="17" font-weight="700">${title}</text>
${out.join('\n')}
</g></svg>
`
}

const assets = new URL('docs-site/src/assets/benchmarks/', root)
mkdirSync(assets, { recursive: true })
writeFileSync(new URL('routes.svg', assets), chart(ROUTES, Object.keys(WORKLOADS), 'Median requests per second (higher is better)'))
writeFileSync(new URL('actions.svg', assets), chart(ACTIONS, ['ping', 'mixed'], 'Server Actions: median requests per second'))

const { machine, versions, settings } = data
const limits = []
if (machine.logicalCpus < 6) {
  limits.push(`the machine had ${machine.logicalCpus} logical CPUs, so the load generator and PostgreSQL had one each instead of two or more`)
}
if (rounds < 10) limits.push(`rounds: ${rounds} instead of ten`)
if (data.dirty) limits.push('it ran with changes that are not committed')

// The verdicts come from the interval, so that a new run cannot leave old claims behind.
const comparisons = [
  ...Object.keys(WORKLOADS).map((w) => ['dotnet', 'node', w, WORKLOADS[w][0]]),
  ...['ping', 'mixed'].map((w) => ['action-dotnet', 'action-node', w, `Server Action, ${w}`]),
].map(([a, b, workload, name]) => ({ name, ...paired(a, b, workload), p99: of(a, workload, 'p99Ms') - of(b, workload, 'p99Ms') }))
const list = (items, none) =>
  items.length
    ? items.map((c) => `- **${c.name}**: ${times(c)} the requests per second of Node, p99 ${c.p99 >= 0 ? '+' : '−'}${ms(Math.abs(c.p99))} ms.`)
    : [none]

const hop = Object.keys(WORKLOADS).map((w) => {
  const cpu = (i) => of(i, w, 'cpuMsPerRequest')
  return `| ${WORKLOADS[w][0]} | ${times(paired('remote', 'node', w))} | ${times(paired('dotnet', 'remote', w))} | ${(cpu('remote') - cpu('node')).toFixed(3)} | ${(cpu('dotnet') - cpu('remote')).toFixed(3)} |`
})

// The simulated and database workloads together, without ping (no work) and primes (CPU only).
const io = ['lookup', 'mixed', 'db', 'serial', 'parallel', 'api']
const spread = (b) => {
  const ratios = io.map((w) => paired('dotnet', b, w).ratio)
  return `${Math.min(...ratios).toFixed(2)}× to ${Math.max(...ratios).toFixed(2)}×`
}
const againstGo = Object.keys(WORKLOADS).map((w) => `| ${WORKLOADS[w][0]} | ${times(paired('dotnet', 'go', w))} |`)

const page = `---
title: Benchmarks
description: Node, Go and .NET behind Next.js, running the same work. What moving an action to C# costs or gains, including where .NET loses.
---

<!-- Generated by benchmarks/report.mjs from benchmarks/results/results.json. Do not edit. -->

What moving a Server Action to C# costs or gains. The same work runs in Node, in Go (with
[Morph](https://github.com/morphtools/morph)) and in .NET with this library, behind the same
Next.js app, on the same CPUs.
${
  limits.length
    ? `
:::caution[Preliminary numbers]
This run does not meet the [method](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/benchmarks) in full: ${limits.join('; ')}.
Read the ratios as indications and run it yourself before you decide on them.
:::
`
    : ''
}
${data.date.slice(0, 10)} · ${machine.cpu}, ${machine.logicalCpus} logical CPUs · Next.js ${versions.next} · Node ${versions.node} · ${versions.go} · Morph ${versions.morph} · .NET ${versions.dotnet} · ${versions.postgres.replace(/ \(Debian.*/, '')} ·
library from ${data.packages} · commit \`${data.commit.slice(0, 8)}\` ·
[raw results](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/benchmarks/results/results.json)

## In short

For the workloads that read a database or wait for I/O, .NET through this library serves:

- ${spread('node')} the requests per second of Node in process;
- ${spread('remote')} the requests per second of Node to Node, which makes the same extra hop;
- ${spread('go')} the requests per second of Go with Morph, which runs in a worker of Next.js.

## What is compared

| Name | Path of a request |
| --- | --- |
| Node | Next.js route handler, work done in TypeScript |
| Go (Morph) | Next.js Go route with \`morph.Handler\` |
| .NET (this library) | Next.js route handler → generated function → ASP.NET Core |
| Node to Node | Next.js route handler → plain \`fetch\` → a separate Node HTTP server |
| .NET direct | ASP.NET Core minimal API, without Next.js |

*Node to Node* separates the cost of the extra hop from the cost of .NET. *.NET direct* shows what
the backend does without Next.js in front. It serves no browser app by itself.

## Where .NET loses

Here .NET through this library serves fewer requests per second than Node in process, and the 95%
interval of the ratio stays below 1.

${list(comparisons.filter((c) => c.high < 1), 'Nowhere in this run.').join('\n')}

## Where .NET wins

${list(comparisons.filter((c) => c.low > 1), 'Nowhere in this run.').join('\n')}

Node runs JavaScript on one thread, so for CPU work a second process also brings a second core.
Compare with *Node to Node* before you credit the language.

## Where the run cannot tell

${list(comparisons.filter((c) => c.low <= 1 && c.high >= 1), 'Nowhere: every difference above is larger than the noise.').join('\n')}

## Against Go

| Workload | .NET compared with Go (Morph): requests/s |
| --- | ---: |
${againstGo.join('\n')}

## The hop, and .NET with this library

*Hop* is Node to Node compared with Node: what a second process costs, whatever its language.
*.NET and the library* is .NET compared with Node to Node: what changes when that second process is
ASP.NET Core and the call goes through the generated function.

| Workload | Hop: requests/s | .NET and the library: requests/s | Hop: CPU ms/request | .NET and the library: CPU ms/request |
| --- | ---: | ---: | ---: | ---: |
${hop.join('\n')}

A ratio above 1 is more requests; a CPU difference below 0 is less CPU.

## Route handlers

![Median requests per second of each implementation, by workload](../../assets/benchmarks/routes.svg)

${Object.entries(WORKLOADS)
  .map(([w, [name, description]]) => `### ${name[0].toUpperCase()}${name.slice(1)}\n\n${description}.\n\n${measurements(ROUTES, w).join('\n')}`)
  .join('\n\n')}

## Server Actions

A real Server Action, called as the browser calls it, Node against .NET. Morph does not produce
Server Actions.

![Median requests per second of the Server Actions](../../assets/benchmarks/actions.svg)

${['ping', 'mixed'].map((w) => `### Server Action, ${w}\n\n${measurements(ACTIONS, w).join('\n')}`).join('\n\n')}

## Method and limits

- ${rounds} rounds of every combination in random order (seed ${settings.seed}), each with fresh server processes.
- ${settings.clients} requests in flight. ${settings.warmup} s of warm-up, then ${settings.seconds} s measured.
- Everything that serves a request shares CPUs ${machine.cpus.servers.join(' and ')}: Next.js, and with it the Go worker, ASP.NET Core or the second Node server. The load generator ran on CPU ${machine.cpus.load.join(', ')} and PostgreSQL on CPU ${machine.cpus.database.join(', ')}.
- Production builds: \`next build\` and \`dotnet publish -c Release\`. .NET: ${settings.dotnet}.
- The same SQL, prepared statements and a pool of 16 connections: \`pg\`, \`pgx\` and Npgsql.
- Every response is compared with the expected JSON. One mismatch stops the run.
- Requests per second, latency, CPU and memory are medians of the rounds. CPU and memory are summed over all serving processes. Memory is resident memory, which counts shared pages twice.
- Ratios are paired within a round: the geometric mean with a 95% Student t interval.
- One \`next start\` process, not one for each core.
- One loopback machine. No cold starts and no network between services. Don't compare these numbers with numbers from another machine, including Morph's published ones.

Run it yourself with \`benchmarks/run.sh\`; see the
[README](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/benchmarks).
`
writeFileSync(new URL('docs-site/src/content/docs/benchmarks.md', root), page)
