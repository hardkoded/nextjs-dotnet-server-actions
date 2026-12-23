---
title: Deploying to Vercel
description: Deploy a Next.js app and its ASP.NET Core backend as one Vercel project, with the backend as a private container service.
---

The [demo](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/demo) deploys as one Vercel project with two services, declared in `vercel.json` at the root of the repository:

```json
{
  "$schema": "https://openapi.vercel.sh/vercel.json",
  "services": {
    "web": {
      "root": "demo/web/",
      "framework": "nextjs",
      "bindings": [
        { "type": "service", "service": "api", "format": "url", "env": "DOTNET_ACTIONS_URL" }
      ]
    },
    "api": {
      "runtime": "container",
      "root": "demo/api/",
      "entrypoint": "Dockerfile"
    }
  },
  "rewrites": [
    { "source": "/(.*)", "destination": { "service": "web" } }
  ]
}
```

| Service | What | Reachable from |
| --- | --- | --- |
| `web` | The Next.js app. | The internet. |
| `api` | The ASP.NET Core backend, as a container built from its `Dockerfile`. | The `web` service only. |

Vercel has no .NET runtime, so the backend runs as a container. Services are private unless a rewrite exposes them, and only `web` has one. The service binding gives `web` the internal address of `api` in `DOTNET_ACTIONS_URL`, which is the variable the runtime already reads. So browsers reach the backend only through Server Actions.

## How a call travels

**There is no reverse proxy in front of the backend.** The one rewrite of `vercel.json` sends all public traffic to Next.js. The backend has no public route: only the Next.js server calls it.

```
Browser
  │  1. POST to the page (a normal Next.js Server Action)
  ▼
Next.js service "web"   ← the only public one
  │  2. POST {DOTNET_ACTIONS_URL}/_server-actions/{group}/{name}
  │     over Vercel's private service binding
  ▼
.NET container "api"    ← private
```

The backend's JSON answer goes back to Next.js, which applies its effects and cookies and answers the browser. [How a call travels](/docs/#how-a-call-travels) describes the four steps, which are the same on any host. Only the private link of step 2 is particular to Vercel. An action costs one more network hop, plus a delay when an idle container has to start.

## Exposing other endpoints

The browser can't reach anything else in the .NET app, such as a REST API, a webhook or a SignalR hub. To expose one, add a rewrite for its path only, above the catch-all:

```json
"rewrites": [
  { "source": "/api/(.*)", "destination": { "service": "api" } },
  { "source": "/(.*)", "destination": { "service": "web" } }
]
```

That part is a reverse proxy, from the browser straight to .NET:

- The backend receives the original path, so map the endpoint at `/api/...`. Next.js no longer gets requests under that path, including its own route handlers there.
- Those endpoints are public. The shared secret protects only the actions, so they need their own authorization. They are on the same origin as the app, so the browser sends its cookies to them: protect the ones that change data against cross-site requests, which Next.js does only for Server Actions.
- **Never expose `/_server-actions` this way**, neither by name nor with a rewrite of everything to `api`.
- **WebSockets and SignalR are untested here.** Vercel [documents WebSockets](https://vercel.com/docs/functions/websockets) for Functions, which is what a container runs as, and closes a connection at the maximum duration of the function. With several instances, SignalR also needs [sticky sessions and a backplane](https://learn.microsoft.com/aspnet/core/signalr/scale).

## With a coding agent

The [`dotnet-server-actions-deploy-vercel` skill](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/.claude/skills/dotnet-server-actions-deploy-vercel) teaches an agent to deploy your own app this way: it writes `vercel.json` and the `Dockerfile` for your folders, sets up the secret, and checks a call end to end. Copy the `.claude/skills/dotnet-server-actions-deploy-vercel` folder into your app.

## Steps

Use a project of its own for the app. If a Vercel project already builds another folder of the
repository, such as a documentation site, deploying the app into it replaces that site.

1. Import the repository in Vercel, with the repository root as the project root.
2. Add one environment variable, for all environments:

   | Variable | Value |
   | --- | --- |
   | `DOTNET_ACTIONS_SECRET` | A long random string. |

   The Next.js server sends it with every action, and the backend reads the same variable as its `SharedSecret`. The backend refuses every call without it outside Development.
3. Deploy.

### From the command line

To deploy without connecting the repository, use the Vercel CLI at the root of the repository:

```bash
npx vercel@latest login
npx vercel@latest project create my-demo
npx vercel@latest link --project my-demo
openssl rand -hex 32 | npx vercel@latest env add DOTNET_ACTIONS_SECRET --environment production
npx vercel@latest deploy --prod
```

`link` can write a `.env.local` file: do not commit it. Unless you connect the
repository to the project, it does not deploy on push: run the last command again to publish a new
version.

## What to know

- **The generated actions must be committed.** The `web` build has no .NET SDK, so it cannot generate them. Check them in CI with `generate-server-actions --check`.
- **The container listens on `$PORT`, or on 80**, where Vercel sends requests. Pass it to Kestrel in the `Dockerfile`.
- **Containers stop when idle and can run as several instances.** Keep state in a database, not in memory. ASP.NET Core creates its cookie encryption keys per instance, so a sign-in can stop being valid: use a [persisted Data Protection key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview).
- **Each service builds from its own folder.** The demo uses the published NuGet and npm packages, so neither service needs the rest of the repository.

## Try the container locally

```bash
docker build -t demo-api demo/api
```

```bash
docker run --rm -p 5000:5000 -e PORT=5000 -e DOTNET_ACTIONS_SECRET=dev-secret demo-api
```

```bash
DOTNET_ACTIONS_SECRET=dev-secret npm run dev --prefix demo/web
```
