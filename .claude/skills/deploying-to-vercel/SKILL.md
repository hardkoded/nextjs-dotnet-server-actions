---
name: deploying-to-vercel
description: Deploy or publish to Vercel an app that uses NextDotnet.ServerActions, that is, a Next.js frontend whose Server Actions run in an ASP.NET Core backend. Use when asked to deploy, publish, host or ship such an app on Vercel, when writing its vercel.json or the backend's Dockerfile, or when a Vercel deployment of it fails or its actions return BACKEND_UNREACHABLE or INVALID_SECRET there.
---

# Deploying to Vercel

One Vercel project with two services:

- **`web`**: the Next.js app. It is the only public one.
- **`api`**: the ASP.NET Core backend. Vercel has no .NET runtime, so it runs as a container built
  from a Dockerfile. It has no rewrite, which keeps it private.

A service binding puts the private address of `api` in `DOTNET_ACTIONS_URL`, the variable the npm
runtime reads. Browsers only ever reach the backend through Server Actions.

## 1. Prepare the repository

Paths below assume `web/` and `api/` next to `vercel.json`. Adapt them to the app. If these files
exist already, check them against this section instead of rewriting them.

`vercel.json`, at the root of the repository:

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

Never add a rewrite to `api`: it would put the backend on the internet.

`api/Dockerfile`, with the name of the app's project in place of `Api`:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
# Vercel tells the container which port to listen on.
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Api.dll"]
```

`root` is the Docker build context. If the backend references projects outside its folder, set
`root` to a folder that holds them all, and `entrypoint` to the path of the Dockerfile inside it.
Add a `.dockerignore` with `bin` and `obj` to the build context.

In the backend, read the secret from the variable the Next.js side uses, so that one variable
configures both:

```csharp
options.SharedSecret = builder.Configuration["DOTNET_ACTIONS_SECRET"];
```

## 2. Check before deploying

1. **The generated actions are committed and current.** The `web` build has no .NET SDK, so it
   cannot generate them:
   ```bash
   dotnet run --project api -- generate-server-actions --check
   ```
2. **The frontend builds** with `npm ci && npm run build` in its folder.
3. **The container runs**, when Docker is available. The call must answer `INVALID_SECRET` without
   the header, and anything else with it (`ACTION_NOT_FOUND` for this made-up action):
   ```bash
   docker build -t api api
   docker run --rm -d --name api -p 8080:8080 -e PORT=8080 -e DOTNET_ACTIONS_SECRET=test api
   curl -X POST localhost:8080/_server-actions/x/y -H 'content-type: application/json' -d '{"args":[]}'
   curl -X POST localhost:8080/_server-actions/x/y -H 'content-type: application/json' -H 'x-server-actions-secret: test' -d '{"args":[]}'
   docker stop api
   ```
4. **State survives a restart.** Containers stop when idle and can run as several instances. Tell
   the user about each of these that applies:
   - Data in memory or on disk is lost. Use a database.
   - ASP.NET Core creates its cookie encryption keys per instance, so users get signed out at random.
     Persist the Data Protection key ring outside the container.

## 3. Deploy

Deploying creates a public site and can cost money, so get the user's go-ahead for the account or
team, the project name, and production or preview. The first deployment of a new project is always
production.

**From Git, in the dashboard.** The best option for a repository on GitHub, because every push
deploys:

1. Import the repository at https://vercel.com/new. Keep the root directory at the folder that
   holds `vercel.json`, not the Next.js folder.
2. Add the environment variable `DOTNET_ACTIONS_SECRET`, for Production and Preview, with a long
   random value such as the output of `openssl rand -hex 32`.
3. Deploy.

**From the command line**, in the folder that holds `vercel.json`, after `vercel login`:

```bash
vercel link
openssl rand -hex 32 | tr -d '\n' | vercel env add DOTNET_ACTIONS_SECRET --environment production,preview --sensitive
vercel deploy --prod
```

`vercel git connect` then makes pushes deploy too.

Never print the secret, commit it, or put it in `vercel.json`. Do not set `DOTNET_ACTIONS_URL` by
hand: the binding provides it. A changed variable only applies to new deployments, so redeploy.

## 4. Verify

A successful build does not show that the two services reach each other. On the deployed site:

1. Open a page that calls an action while it renders.
2. Submit a form, once with invalid input and once with valid input.
3. If the app has sign-in, sign in and reload.
4. Confirm the backend is private: a POST to `/_server-actions/x/y` on the public URL must answer
   with a page of the Next.js app, not with JSON that has an `error.code`.

`vercel inspect <deployment-url>` shows the state of a deployment, and
`vercel logs --environment production --since 5m` its logs. Report what was checked and what was not.

## Troubleshooting

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The binding is missing or its `env` is not `DOTNET_ACTIONS_URL`, or the container crashed or does not listen on `$PORT`. |
| `INVALID_SECRET` | `DOTNET_ACTIONS_SECRET` is not set for that environment (Preview and Production are separate), was added after the deployment, or the backend does not read it. |
| `ACTION_NOT_FOUND` | The committed TypeScript does not match the C#. Regenerate, commit, redeploy. |
| `web` build: cannot find `@/actions/...` | The generated files are not committed. |
| Only the frontend deploys | The project's root directory is the Next.js folder, so Vercel does not see `vercel.json`. |
| Container build: a project or file is not found | It is outside `root`, the build context. |
| Users are signed out at random | The Data Protection keys are not persisted. |

In production Next.js hides the message of thrown errors from the browser, so look for these codes
in the logs. The Vercel configuration changes over time: if it is rejected, check
https://vercel.com/docs/services.
