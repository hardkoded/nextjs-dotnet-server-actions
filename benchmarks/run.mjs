// Runs inside the benchmark image: starts PostgreSQL, then a fresh server for every trial.
// Start it with run.sh. The method is described in README.md.
import { spawn, execFileSync } from 'node:child_process'
import { once } from 'node:events'
import { readdirSync, readFileSync, writeFileSync, mkdirSync } from 'node:fs'
import { connect } from 'node:net'
import os from 'node:os'
import { createInterface } from 'node:readline'
import { setTimeout as delay } from 'node:timers/promises'
import { parseArgs } from 'node:util'

const HOST = '127.0.0.1'
const ROOT = '/work'
const WORKLOADS = ['ping', 'lookup', 'mixed', 'primes', 'db', 'serial', 'parallel', 'api']
const ACTION_WORKLOADS = ['ping', 'mixed']

// The processes that serve each implementation.
const IMPLEMENTATIONS = {
  node: { label: 'Node', path: '/api/node/', servers: ['next'] },
  go: { label: 'Go (Morph)', path: '/api/go/', servers: ['next'] },
  dotnet: { label: '.NET (this library)', path: '/api/dotnet/', servers: ['dotnet', 'next'] },
  remote: { label: 'Node to Node', path: '/api/remote/', servers: ['remote', 'next'] },
  direct: { label: '.NET direct', path: '/direct/', servers: ['dotnet'] },
  'action-node': { label: 'Server Action, Node', action: 'node', servers: ['next'] },
  'action-dotnet': { label: 'Server Action, .NET', action: 'dotnet', servers: ['dotnet', 'next'] },
}

const { values: args } = parseArgs({
  options: {
    check: { type: 'boolean', default: false },
    'few-cpus': { type: 'boolean', default: false },
    rounds: { type: 'string', default: '10' },
    warmup: { type: 'string', default: '10' },
    seconds: { type: 'string', default: '15' },
    clients: { type: 'string', default: '100' },
    seed: { type: 'string', default: '13' },
  },
})
const settings = Object.fromEntries(['rounds', 'warmup', 'seconds', 'clients', 'seed'].map((k) => [k, Number(args[k])]))

/** The CPUs of the servers, the load generator and PostgreSQL. They do not overlap. */
function assignCpus() {
  const available = /Cpus_allowed_list:\s*(\S+)/
    .exec(readFileSync('/proc/self/status', 'utf8'))[1]
    .split(',')
    .flatMap((range) => {
      const [from, to = from] = range.split('-').map(Number)
      return Array.from({ length: to - from + 1 }, (_, i) => from + i)
    })
  // A check measures nothing, so it runs anywhere.
  if (args.check) return { servers: available, load: available, database: available }
  if (available.length >= 6) {
    return { servers: available.slice(0, 2), load: available.slice(2, 4), database: available.slice(4) }
  }
  if (available.length === 4 && args['few-cpus']) {
    return { servers: available.slice(0, 2), load: [available[2]], database: [available[3]] }
  }
  throw new Error('Timings need six CPUs. With four, pass --few-cpus: the results say that they used it.')
}

const cpus = assignCpus()
const started = new Set()

function start(command, cpuList, options = {}) {
  const child = spawn('taskset', ['-c', cpuList.join(','), ...command], { stdio: ['pipe', 'pipe', 'inherit'], ...options })
  started.add(child)
  child.on('exit', () => started.delete(child))
  return child
}

async function stop(child) {
  if (child.exitCode !== null || child.signalCode !== null) return
  const exited = once(child, 'exit')
  child.kill('SIGTERM')
  const timer = setTimeout(() => child.kill('SIGKILL'), 5000)
  await exited
  clearTimeout(timer)
}

async function listening(child, port) {
  for (let attempt = 0; attempt < 600; attempt++) {
    if (child.exitCode !== null) break
    const open = await new Promise((resolve) => {
      const socket = connect(port, HOST)
      const done = (value) => {
        socket.destroy()
        resolve(value)
      }
      socket.once('connect', () => done(true)).once('error', () => done(false))
      socket.setTimeout(250, () => done(false))
    })
    if (open) return
    await delay(50)
  }
  throw new Error(`Nothing listens on port ${port}.`)
}

async function startDatabase() {
  const data = '/tmp/pg'
  execFileSync('initdb', ['-D', data, '-U', 'postgres', '--no-locale', '-E', 'UTF8', '-A', 'trust'], { stdio: 'ignore' })
  const postgres = start(['postgres', '-D', data, '-p', '5432', '-h', HOST, '-k', '/tmp'], cpus.database, {
    stdio: ['ignore', 'ignore', 'ignore'],
  })
  await listening(postgres, 5432)
  for (let attempt = 0; ; attempt++) {
    try {
      execFileSync('pg_isready', ['-h', HOST, '-U', 'postgres'], { stdio: 'ignore' })
      break
    } catch (error) {
      if (attempt > 100) throw error
      await delay(100)
    }
  }
  execFileSync('psql', ['-X', '-q', '-v', 'ON_ERROR_STOP=1', '-h', HOST, '-U', 'postgres', '-f', `${ROOT}/benchmarks/seed.sql`], {
    stdio: 'inherit',
  })
}

const SECRET = 'benchmark-secret'
const PORTS = { next: 3000, dotnet: 5000, remote: 4000 }

const environment = {
  ...process.env,
  NODE_ENV: 'production',
  BENCH_DATABASE_URL: `postgres://postgres@${HOST}:5432/postgres?sslmode=disable`,
  BENCH_NPGSQL: `Host=${HOST};Port=5432;Username=postgres;Database=postgres;SSL Mode=Disable`,
  BENCH_REMOTE_URL: `http://${HOST}:${PORTS.remote}`,
  DOTNET_ACTIONS_URL: `http://${HOST}:${PORTS.dotnet}`,
  DOTNET_ACTIONS_SECRET: SECRET,
}

const SERVERS = {
  next: () =>
    start(['node', 'node_modules/next/dist/bin/next', 'start', '--hostname', HOST, '--port', String(PORTS.next)], cpus.servers, {
      cwd: `${ROOT}/benchmarks/web`,
      env: environment,
      stdio: ['ignore', 'ignore', 'inherit'],
    }),
  dotnet: () =>
    start(['dotnet', 'Benchmarks.Api.dll'], cpus.servers, {
      cwd: '/opt/api',
      env: { ...environment, ASPNETCORE_ENVIRONMENT: 'Production', ASPNETCORE_URLS: `http://${HOST}:${PORTS.dotnet}` },
      stdio: ['ignore', 'ignore', 'inherit'],
    }),
  remote: () =>
    start(['node', 'server.ts'], cpus.servers, {
      cwd: `${ROOT}/benchmarks/web`,
      env: { ...environment, PORT: String(PORTS.remote) },
      stdio: ['ignore', 'ignore', 'inherit'],
    }),
}

/** The id Next.js gave to an action, from the manifest of the build. */
function actionId(runtime, workload) {
  const manifest = JSON.parse(readFileSync(`${ROOT}/benchmarks/web/.next/server/server-reference-manifest.json`, 'utf8'))
  const name = runtime === 'node' ? `node${workload[0].toUpperCase()}${workload.slice(1)}` : workload
  const file = runtime === 'node' ? 'lib/actions' : 'actions-dotnet/bench'
  const found = Object.entries(manifest.node).filter(([, a]) => a.exportedName === name && a.filename.includes(file))
  if (found.length !== 1) throw new Error(`Found ${found.length} actions named ${name} in ${file}.`)
  return found[0][0]
}

/** CPU seconds and resident memory of the processes and everything they started. */
function sample(roots) {
  const processes = new Map()
  for (const pid of readdirSync('/proc').filter((name) => /^\d+$/.test(name))) {
    try {
      // The fields after the command name, which can contain spaces: state, ppid, ...
      const stat = readFileSync(`/proc/${pid}/stat`, 'utf8')
      const fields = stat.slice(stat.lastIndexOf(')') + 2).split(' ')
      const rss = /VmRSS:\s*(\d+)/.exec(readFileSync(`/proc/${pid}/status`, 'utf8'))
      processes.set(Number(pid), {
        parent: Number(fields[1]),
        cpu: (Number(fields[11]) + Number(fields[12])) / 100,
        rss: rss ? Number(rss[1]) / 1024 : 0,
      })
    } catch {
      // The process exited while it was read.
    }
  }
  const tree = new Set(roots)
  for (let size = 0; size !== tree.size; ) {
    size = tree.size
    for (const [pid, info] of processes) if (tree.has(info.parent)) tree.add(pid)
  }
  const found = [...tree].map((pid) => processes.get(pid)).filter(Boolean)
  return {
    cpu: found.reduce((sum, p) => sum + p.cpu, 0),
    rss: found.reduce((sum, p) => sum + p.rss, 0),
    processes: found.length,
  }
}

async function trial(name, workload) {
  const implementation = IMPLEMENTATIONS[name]
  const servers = []
  let load
  try {
    for (const server of implementation.servers) {
      const child = SERVERS[server]()
      servers.push(child)
      await listening(child, PORTS[server])
    }
    const port = implementation.servers.includes('next') ? PORTS.next : PORTS.dotnet
    const target = implementation.action
      ? ['-url', `http://${HOST}:${port}/actions-page`, '-action', actionId(implementation.action, workload)]
      : ['-url', `http://${HOST}:${port}${implementation.path}`]
    const command = ['/usr/local/bin/load', ...target, '-workload', workload, '-clients', args.clients, '-warmup', args.warmup, '-seconds', args.seconds]
    if (args.check) command.push('-check')

    load = start(command, cpus.load)
    const exited = once(load, 'exit')
    const lines = createInterface({ input: load.stdout })[Symbol.asyncIterator]()
    if (args.check) {
      const [code] = await exited
      if (code !== 0) throw new Error(`${name} ${workload} does not return the expected responses.`)
      return undefined
    }

    if ((await lines.next()).value !== 'ready') throw new Error(`The warm-up of ${name} ${workload} failed.`)
    const pids = servers.map((child) => child.pid)
    const first = sample(pids)
    const memory = [first.rss]
    load.stdin.write('1')
    const output = lines.next()
    while (load.exitCode === null) {
      await Promise.race([exited, delay(100)])
      memory.push(sample(pids).rss)
    }
    const last = sample(pids)
    if (load.exitCode !== 0) throw new Error(`The load of ${name} ${workload} failed.`)
    if (last.processes !== first.processes) throw new Error(`The processes of ${name} changed during the measurement.`)
    const measured = JSON.parse((await output).value)
    memory.sort((a, b) => a - b)
    return {
      ...measured,
      cpuMsPerRequest: (1000 * (last.cpu - first.cpu)) / measured.requests,
      cores: (last.cpu - first.cpu) / measured.seconds,
      medianRssMiB: memory[Math.floor(memory.length / 2)],
      peakRssMiB: memory.at(-1),
      processes: last.processes,
    }
  } finally {
    if (load) await stop(load)
    for (const server of servers.reverse()) await stop(server)
  }
}

/** Mulberry32: the same seed gives the same order of trials. */
function random(seed) {
  return () => {
    let t = (seed = (seed + 0x6d2b79f5) | 0)
    t = Math.imul(t ^ (t >>> 15), t | 1)
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61)
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296
  }
}

function shuffle(items, next) {
  const copy = [...items]
  for (let i = copy.length - 1; i > 0; i--) {
    const j = Math.floor(next() * (i + 1))
    ;[copy[i], copy[j]] = [copy[j], copy[i]]
  }
  return copy
}

const trials = Object.keys(IMPLEMENTATIONS).flatMap((name) =>
  (IMPLEMENTATIONS[name].action ? ACTION_WORKLOADS : WORKLOADS).map((workload) => ({ implementation: name, workload })),
)

const version = (command, ...rest) => execFileSync(command, rest, { encoding: 'utf8', cwd: `${ROOT}/benchmarks/web` }).trim()

try {
  await startDatabase()

  if (args.check) {
    for (const { implementation, workload } of trials) {
      await trial(implementation, workload)
      console.log(`${implementation} ${workload}: OK`)
    }
    console.log(`All ${trials.length} combinations return the expected responses.`)
  } else {
    const report = {
      date: new Date().toISOString(),
      commit: process.env.BENCH_COMMIT,
      dirty: process.env.BENCH_DIRTY === 'true',
      packages: process.env.BENCH_PACKAGES || 'this checkout',
      machine: {
        cpu: os.cpus()[0].model,
        logicalCpus: os.cpus().length,
        memoryGiB: Math.round(os.totalmem() / 2 ** 30),
        kernel: os.release(),
        arch: os.arch(),
        cpus,
      },
      versions: {
        node: process.version,
        next: version('node', '-p', "require('next/package.json').version"),
        go: version('go', 'version').split(' ')[2],
        morph: version('node', '-p', "require('@morphtools/core/package.json').version"),
        dotnet: readFileSync('/opt/dotnet-runtime-version', 'utf8').trim(),
        postgres: version('postgres', '--version'),
      },
      settings: {
        ...settings,
        dotnet: 'Release, ASPNETCORE_ENVIRONMENT=Production, default tiered compilation, dynamic PGO and GC of the web SDK',
      },
      implementations: Object.fromEntries(Object.entries(IMPLEMENTATIONS).map(([k, v]) => [k, v.label])),
      runs: [],
    }
    mkdirSync(`${ROOT}/benchmarks/results`, { recursive: true })
    const next = random(settings.seed)
    for (let round = 1; round <= settings.rounds; round++) {
      for (const { implementation, workload } of shuffle(trials, next)) {
        const result = await trial(implementation, workload)
        report.runs.push({ round, implementation, workload, ...result })
        console.log(`round ${round}/${settings.rounds} ${implementation} ${workload}: ${Math.round(result.rps)} req/s`)
        writeFileSync(`${ROOT}/benchmarks/results/results.json`, JSON.stringify(report, null, 1) + '\n')
      }
    }
  }
} finally {
  for (const child of [...started].reverse()) await stop(child)
}
