# Benchmarks

The same work in Node, Go and .NET behind Next.js, modelled on
[Morph's benchmarks](https://github.com/morphtools/morph/tree/main/benchmarks). The results are on
the [Benchmarks page](https://www.hardkoded.com/nextjs-dotnet-server-actions/benchmarks/) of the
documentation, including where .NET loses.

```bash
benchmarks/run.sh --check   # only verify that all implementations return the same responses
benchmarks/run.sh           # measure, then write results/results.json and the Benchmarks page
```

Docker is all it needs. A full run takes about three and a half hours: keep the machine idle.
Commit your changes first, or the results say that they were not.

| Option | Default | |
| --- | --- | --- |
| `--rounds` | 10 | Rounds of every combination. |
| `--warmup` | 10 | Seconds of load before the measurement, for the JIT of V8 and .NET. |
| `--seconds` | 15 | Measured seconds. |
| `--clients` | 100 | Requests in flight. |
| `--seed` | 13 | The seed of the random order. |
| `--few-cpus` | off | Measure with four CPUs instead of the six it asks for. The page calls the numbers preliminary. |
| `BENCH_PACKAGES=x.y.z` | | Measure the published NuGet and npm packages of that version instead of this checkout. |

`node benchmarks/report.mjs` regenerates the page and the charts from the saved results.

## Implementations

| Name | Path of a request |
| --- | --- |
| Node | Next.js route handler, work done in TypeScript |
| Go (Morph) | Next.js Go route with `morph.Handler` |
| .NET (this library) | Next.js route handler that calls the generated function, which calls ASP.NET Core |
| Node to Node | Next.js route handler that calls the same work in a separate Node HTTP server |
| .NET direct | ASP.NET Core minimal API, without Next.js |

All of them live in one Next.js app, on one version of Next.js, with Morph's experimental
`goRoutes` turned on. Route handlers let one HTTP client call every implementation and compare the
same JSON. They skip the Server Action protocol, so the run also calls a real Server Action, Node
against .NET: the client posts to the page as the browser does, and compares the returned value.

## Workloads

| Workload | Work |
| --- | --- |
| ping | None: the fixed cost of a call. |
| lookup | One PostgreSQL row by primary key. |
| mixed | 64 rows, validated and transformed. The headline. |
| primes | CPU only: the primes up to 20,000 by trial division. |
| db, serial, parallel, api | Simulated I/O: 5 ms, 3 × 5 ms in sequence and in parallel, 40 ms. |

Server Actions are measured with ping and mixed.

## Method

- One image with pinned versions of Node, Go, .NET, Next.js and PostgreSQL (`Dockerfile`).
- Production builds: `next build`, and `dotnet publish -c Release` run in the Production
  environment with the shared secret set. .NET keeps the defaults of a web app.
- Next.js and whatever it calls (the Go worker, ASP.NET Core, the Node server) share two CPUs.
  The load generator has two others and PostgreSQL the rest.
- CPU time and resident memory are summed over all serving processes.
- The same SQL, prepared statements and a pool of 16 connections: `pg`, `pgx` and Npgsql.
- Every combination gets fresh server processes and a warm-up in every round, in random order.
- The client compares every response with the expected JSON. A mismatch stops the run.

## Limits

One machine, over loopback: no cold starts, and no network between Next.js and the backend. The
drivers use different wire formats. The CPU sets are not reserved on the host. Numbers from
different machines, including Morph's published ones, cannot be compared.

## Credits

The load generator, the seed data, the TypeScript work and the Go handlers are adapted from Morph,
Copyright (c) 2026 Edoardo Ranghieri, under the MIT license: see [LICENSE-morph](LICENSE-morph).
