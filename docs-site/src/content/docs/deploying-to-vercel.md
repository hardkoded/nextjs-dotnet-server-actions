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

## With a coding agent

The [`dotnet-server-actions-deploy-vercel` skill](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/.claude/skills/dotnet-server-actions-deploy-vercel) teaches an agent to deploy your own app this way: it writes `vercel.json` and the `Dockerfile` for your folders, sets up the secret, and checks a call end to end. Copy the `.claude/skills/dotnet-server-actions-deploy-vercel` folder into your app.

## Steps

1. Import the repository in Vercel, with the repository root as the project root.
2. Add one environment variable, for all environments:

   | Variable | Value |
   | --- | --- |
   | `DOTNET_ACTIONS_SECRET` | A long random string. |

   The Next.js server sends it with every action, and the backend reads the same variable as its `SharedSecret`. The backend refuses every call without it outside Development.
3. Deploy.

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
