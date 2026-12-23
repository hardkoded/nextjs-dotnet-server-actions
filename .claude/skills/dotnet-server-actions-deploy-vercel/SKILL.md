---
name: dotnet-server-actions-deploy-vercel
description: Deploy to Vercel an app built with NextDotnet.ServerActions, a Next.js frontend plus its ASP.NET Core backend, as one project with the backend as a private container. Use when asked to deploy, host or publish such an app on Vercel, to write its vercel.json or Dockerfile, or when its Server Actions fail on Vercel with BACKEND_UNREACHABLE, INVALID_SECRET or a 502.
---

# Deploy to Vercel

The app deploys as **one Vercel project with two services**:

| Service | What | Reachable from |
| --- | --- | --- |
| `web` | The Next.js app. | The internet. |
| `api` | The ASP.NET Core backend, as a container. Vercel has no .NET runtime. | `web` only. |

A service binding gives `web` the internal address of `api` in `DOTNET_ACTIONS_URL`, which the
runtime already reads. Vercel Services and container images are in beta: if something here does not
match what Vercel does, check https://vercel.com/docs/services.

## 1. Look at the app

Find these first, and use them in place of `web/`, `api/` and `Api.csproj` below:

- The folder of the Next.js app (the one with `next.config.*`).
- The folder and `.csproj` of the backend, its target framework (`net8.0`, `net10.0`, ...), and
  every `ProjectReference` in it.
- The nearest folder that holds both. `vercel.json` goes there, and it is the Vercel project root.

If there is already a `vercel.json` or a `Dockerfile`, edit it. Do not replace it. If the two halves
are in different repositories, stop and ask: services deploy from one.

## 2. `vercel.json`

```json
{
  "$schema": "https://openapi.vercel.sh/vercel.json",
  "services": {
    "web": {
      "root": "web/",
      "framework": "nextjs",
      "bindings": [
        { "type": "service", "service": "api", "format": "url", "env": "DOTNET_ACTIONS_URL" }
      ]
    },
    "api": {
      "runtime": "container",
      "root": "api/",
      "entrypoint": "Dockerfile"
    }
  },
  "rewrites": [
    { "source": "/(.*)", "destination": { "service": "web" } }
  ]
}
```

- `root` is relative to `vercel.json`. `entrypoint` is relative to the service's `root`.
- **Add no rewrite to `api`.** A service without one is private, so browsers reach the backend only
  through Server Actions. If the backend also serves public routes (a REST API, webhooks, an OAuth
  callback, a SignalR hub), ask before exposing them: see below.
- With `services`, settings such as `framework`, `buildCommand` and `installCommand` go inside a
  service, not at the top level.

### Exposing other endpoints

The Next.js server is not a reverse proxy: it makes its own request to the backend for each action.
A rewrite to `api` is one, from the browser straight to .NET. Once the user agrees, rewrite only the
public paths, above the catch-all:

```json
"rewrites": [
  { "source": "/api/(.*)", "destination": { "service": "api" } },
  { "source": "/(.*)", "destination": { "service": "web" } }
]
```

- The backend receives the original path, so its endpoint must be mapped at `/api/...`. Check that
  the Next.js app has no route under that path: it would stop receiving those requests.
- The shared secret protects only the actions. Each exposed endpoint needs its own authorization,
  and protection against cross-site requests if it changes data and uses cookies.
- No rewrite may send `/_server-actions` (or the `RoutePrefix` of the app) to `api`.
- WebSockets and SignalR through such a rewrite are untested. Connections close at the function's
  maximum duration, and SignalR with several instances needs sticky sessions and a backplane. Tell
  the user, and verify on a preview deployment.

## 3. The backend's `Dockerfile`

In the backend folder. Match the image tags to the target framework.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
# Vercel sends requests to port 80, unless the project sets PORT.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-80} exec dotnet Api.dll"]
```

- Keep `0.0.0.0`: a container that listens on `localhost` answers with a 502.
- The DLL is named after the project, unless the `.csproj` sets `AssemblyName`.
- Add a `.dockerignore` next to it with `bin` and `obj`.
- **The build only sees the backend's `root`.** If the backend references projects outside it, or
  uses `Directory.Build.props`, `Directory.Packages.props`, `global.json` or `nuget.config` from a
  parent folder, set the `root` of `api` to the folder that holds all of them, put the `Dockerfile`
  and `.dockerignore` there, and publish the backend by its path. Write `**/bin` and `**/obj` in that
  `.dockerignore`.

## 4. The shared secret

Outside Development the backend refuses every call without a secret. The Next.js runtime sends
`DOTNET_ACTIONS_SECRET`, so read the same variable in the backend's `AddServerActions`:

```csharp
options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"]
    ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
```

Never write the value in `vercel.json`, a `Dockerfile`, `appsettings*.json` or a committed `.env`
file. Do not use `AllowCallsWithoutSecret` in its place.

## 5. The generated actions

The `web` build has no .NET SDK, so the generated TypeScript must be in git. From the project root:

```bash
dotnet run --project api -- generate-server-actions --check
```

If it fails, run it without `--check` and commit the result. Also check that `.gitignore` and
`.vercelignore` do not exclude the folder. If the project has CI, add the `--check` command to it.

## 6. What breaks on Vercel

Containers stop when idle and can run as several instances. Look for these in the backend and tell
the user what you find, before deploying:

- **In-memory state** (a singleton with a list or a dictionary, `AddDistributedMemoryCache`,
  in-memory sessions, SQLite or other files on disk) is lost or differs between requests. It needs a
  database or another store outside the container.
- **Data Protection keys** are created per instance, so cookie sign-ins, antiforgery tokens and
  anything else protected can stop being valid. A real app needs a
  [persisted key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview).
- **A function takes a request body of up to 4.5 MB** by default, so large file uploads fail.

Do not add a database or a key store unless the user asks.

## 7. Test locally

With Docker running, check that the services work together. `vercel dev` gives the container the
variables of a `.env` file next to `vercel.json`, not those of your shell or of `.env.local`. Put
`DOTNET_ACTIONS_SECRET=dev-secret` in that file, keep it out of git and of the upload (`.gitignore`
and `.vercelignore`), and do not overwrite a `.env` that is already there. Then, from its folder:

```bash
npm ci --prefix web
npx vercel@latest dev --local
```

Open the app and run an action. If that is not possible, at least build the image:
`docker build -t api api`.

## 8. Deploy

Deploying needs the user's Vercel account and creates a public site. **Ask before you do it**, and
never log in or create a project on your own. Once the user agrees:

```bash
npx vercel@latest login                          # the user completes it in the browser
npx vercel@latest project ls                     # see below before you create or link one
npx vercel@latest project create <name>          # skip if the app already has its project
npx vercel@latest link --project <name>          # at the folder of vercel.json
npx vercel@latest env add DOTNET_ACTIONS_SECRET --environment production    # a long random string
npx vercel@latest env add DOTNET_ACTIONS_SECRET --environment preview
npx vercel@latest deploy                         # a preview
npx vercel@latest deploy --prod                  # after the preview works
```

- Before you create or link a project, look for one that already deploys this repository:
  `npx vercel@latest project inspect <name>` shows its Root Directory and Git repository. It may
  build another folder, such as a documentation site, and deploying the app into it would replace
  that site. Create a separate project instead. Ask the user if they use other teams (`--scope`).
- Generate the secret with `openssl rand -hex 32`, and pass it on stdin so it does not end up in the
  shell history or your output:
  `openssl rand -hex 32 | npx vercel@latest env add DOTNET_ACTIONS_SECRET --environment production`.
- `link` can write a `.env.local` file and add it to `.gitignore`. Check `git status` afterwards,
  and never commit that file.
- If the project already existed with another Framework Preset and only one half is built, set the
  preset to **Services** in the project's build settings.
- To deploy on every push, connect the repository in Vercel, with the folder of `vercel.json` as the
  project's Root Directory.

## 9. Verify a call end to end

A deployment that is Ready proves only that both halves built. Open the deployment URL and use a
page that runs an action, both one that reads and one that changes something. Then check the logs
(`npx vercel@latest logs <url>`): the backend logs `Mapped N server actions` when its container starts.
A preview behind Deployment Protection answers plain `curl` with a sign-in page; use `npx vercel@latest curl`
or ask the user to open it.

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The binding is missing, or it sets a variable other than `DOTNET_ACTIONS_URL`. A `DOTNET_ACTIONS_URL` in the project settings or in `configureServerActions` can override it: remove it. |
| `INVALID_SECRET`, or every call refused | `DOTNET_ACTIONS_SECRET` is not set for this environment, or the backend does not read it. Redeploy after adding it. |
| `INVALID_RESPONSE` with status 502 | The container does not listen on the port Vercel calls. See the `CMD` above, and check `PORT` in the project settings. |
| `ACTION_NOT_FOUND` | The committed TypeScript is stale. See step 5. |
| 404 on every page, and a build that takes about a second | Nothing was built. The build log says `Build output contains no "functions", "static", or "services" directory`, and may say `Downloading 0 deployment files`. Deploy from the folder of `vercel.json`, and check that the app's files are in it. |
| Signed out at random, or data disappears | Step 6. |
| The build of `web` fails in a page that calls an action | Bindings do not resolve during builds. Do not call actions from `generateStaticParams` or other build-time code. |
