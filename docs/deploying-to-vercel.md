# Deploying the demo to Vercel

The repository deploys as one Vercel project with two services, declared in `vercel.json`:

| Service | What | Reachable from |
| --- | --- | --- |
| `web` | The Next.js app in `demo/web`. | The internet. |
| `api` | The ASP.NET Core backend, as a container built from `demo/api/Dockerfile`. | The `web` service only. |

Vercel has no .NET runtime, so the backend runs as a container. Services are private unless a
rewrite exposes them, and only `web` has one. A service binding gives `web` the internal address of
`api` in `DOTNET_ACTIONS_URL`, which is the variable the runtime already reads. So browsers reach
the backend only through Server Actions.

## How a call travels

There is no reverse proxy in front of the backend: the Next.js server makes its own request.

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

The backend answers with JSON, and Next.js applies its effects and cookies and answers the browser. See [How a call travels](https://www.hardkoded.com/nextjs-dotnet-server-actions/docs/#how-a-call-travels) for each step, and [Exposing other endpoints](https://www.hardkoded.com/nextjs-dotnet-server-actions/deploying-to-vercel/#exposing-other-endpoints) before you add a rewrite to `api`.

## With a coding agent

The [`dotnet-server-actions-deploy-vercel` skill](../.claude/skills/dotnet-server-actions-deploy-vercel/SKILL.md) teaches an agent to deploy your own app this way: it writes `vercel.json` and the `Dockerfile` for your folders, sets up the secret, and checks a call end to end. Copy the `.claude/skills/dotnet-server-actions-deploy-vercel` folder into your app.

## Steps

Use a project of its own for the app. If a Vercel project already builds another folder of the
repository, such as a documentation site, deploying the app into it replaces that site.

1. Import the repository in Vercel, with the repository root as the project root.
2. Add one environment variable, for all environments:

   | Variable | Value |
   | --- | --- |
   | `DOTNET_ACTIONS_SECRET` | A long random string. |

   The Next.js server sends it with every action, and the demo backend reads the same variable as
   its `SharedSecret`. The backend refuses every call without it outside Development.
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

- **The generated actions must be committed.** The `web` build has no .NET SDK, so it cannot
  generate `demo/web/src/actions`. CI checks that they are up to date.
- **The demo keeps its state in memory.** Containers stop when idle and can run as several
  instances, so the todos reset. ASP.NET Core also creates its cookie encryption keys per instance,
  so a sign-in can stop being valid. A real app needs a database and a
  [persisted Data Protection key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview).
- **The container listens on `$PORT`, or on 80**, where Vercel sends requests. The Dockerfile
  passes it to Kestrel.
- **Each service builds from its own folder.** The demo uses the published NuGet and npm packages,
  so neither service needs the rest of the repository.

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
