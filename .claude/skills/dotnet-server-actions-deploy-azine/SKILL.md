---
name: dotnet-server-actions-deploy-azine
description: Deploy to Azure Container Apps with the azine CLI an app built with NextDotnet.ServerActions, a Next.js frontend plus its ASP.NET Core backend, with the backend on internal ingress and no Bicep files. Use when asked to deploy such an app with azine, to write its azine.json, or when its Server Actions fail after an azine deployment with BACKEND_UNREACHABLE, INVALID_SECRET or INVALID_RESPONSE.
---

# Deploy to Azure with azine

[azine](https://azine.dev) builds the app and creates its Azure resources from one file, `azine.json`.
The app deploys as **two container apps in one Container Apps environment**:

| Container app | What | Reachable from |
| --- | --- | --- |
| `<name>-web` | The Next.js app. | The internet. |
| `<name>-api` | The ASP.NET Core backend, on internal ingress. | Apps in the same environment only. |

azine sets `DOTNET_ACTIONS_URL` on `web` to the internal address of `api`, which the runtime already
reads. `DOTNET_ACTIONS_SECRET` is a random value that you or the user make, the same for both apps. If
something here does not match what azine does, run `npx azine <command> --help` or check https://azine.dev/docs.

To deploy with Bicep files instead, use the `dotnet-server-actions-deploy-azure` skill. Do not mix
the two in one resource group.

## 1. Look at the app

Find these first, and use them in place of `web/`, `api/` and `Api.csproj` below:

- The folder of the Next.js app (the one with `next.config.*`).
- The folder and `.csproj` of the backend, its target framework (`net8.0`, `net10.0`, ...), and
  every `ProjectReference` in it.
- The variables both halves need at run time, such as connection strings and API keys.
- A name for the project: lowercase letters, numbers and hyphens, starting with a letter. It
  replaces `myapp` below.

Run azine at the nearest folder that holds both halves: `azine.json` goes there. If there is already
an `azine.json`, edit it. Do not replace it.

## 2. Dockerfiles

azine uses the `Dockerfile` in the folder of an app. If there is none, it builds the image with
[Railpack](https://railpack.com), which works out the build from the code, for Next.js and for .NET.
So do not write a `Dockerfile` unless the app needs it:

- **The backend needs files from outside its folder**: a `ProjectReference`, `Directory.Build.props`,
  `Directory.Packages.props`, `global.json` or `nuget.config` in a parent folder. Put a `Dockerfile`
  in the folder that holds all of them, often the root of the repository, and publish the backend by
  its path, as below. Write it before step 3. That folder is then the `path` of the backend in
  `azine.json`, `.` for the root. Azure then does not keep the Data Protection keys: see step 6.
- **The app already has one**, for Vercel for example. Keep it.

Match the image tags to the target framework:

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish api/Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_ENVIRONMENT=Production
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Api.dll"]
```

- **The container must listen on `PORT`**, on `0.0.0.0`. azine sets `PORT` to 8080, or to the port of
  an `EXPOSE` line.
- The DLL is named after the project, unless the `.csproj` sets `AssemblyName`.
- Next to each `Dockerfile`, a `.dockerignore` must leave out `**/bin`, `**/obj`, `**/node_modules`,
  `**/.next` and `**/.env*`. Without the last one, a local secret can go into the image. An app without
  a `Dockerfile` does not need the file: azine keeps `.env*` files out of what Railpack builds.

## 3. `azine.json`

Write the file with these two commands. They need no Azure account and create nothing in Azure.
`--app` takes the name of the folder that is the `path` of the app, and for `.` the name of the
repository's own folder:

```bash
npx azine template --json --yes --project-name myapp --app api --access internal
npx azine template --json --yes --app web --access public
```

They also add `azine.local.json` to `.gitignore`. azine names each app after its folder. Then edit
`azine.json`: rename the apps, add the settings below, and keep the fields that are not shown here as
azine wrote them:

```json
{
  "name": "myapp",
  "apps": [
    {
      "name": "myapp-api",
      "path": "api",
      "access": "internal",
      "cpu": 0.25,
      "memory": "0.5Gi",
      "minReplicas": 1,
      "maxReplicas": 1,
      "env": { "DOTNET_ACTIONS_SECRET": ["production"] }
    },
    {
      "name": "myapp-web",
      "path": "web",
      "cpu": 0.5,
      "memory": "1Gi",
      "minReplicas": 1,
      "maxReplicas": 3,
      "env": {
        "DOTNET_ACTIONS_URL": ["production", "preview"],
        "DOTNET_ACTIONS_SECRET": ["production"]
      },
      "addresses": { "DOTNET_ACTIONS_URL": { "app": "myapp-api" } }
    }
  ]
}
```

- The names of the apps are free, but the rest of this skill uses `myapp-api` and `myapp-web`. They
  cannot change after the first deployment.
- `addresses` names the backend's entry in `apps`. If you rename one, rename the other.
- `env` holds the names of variables, **never their values**. Add the app's other variables, such as
  `ConnectionStrings__Default`, to the app that reads them. Step 7 gives them their values.
  `production` is where the variable applies.
- azine can say that the folder of the backend is not in the file when its `path` is a parent folder.
  Ignore that: adding it would deploy the backend twice.
- `cpu` and `memory` go together, with twice as many Gi as cores. Without the replica settings, Azure
  runs 0 to 10 replicas, and the first action after a quiet period can fail while `api` starts.
- Raise `maxReplicas` of `api` only if it keeps no state in memory: see step 6.
- **Keep `"access": "internal"` on `api`**, so browsers reach the backend only through Server Actions. If
  it also serves public routes (a REST API, webhooks, an OAuth callback), ask first: public access
  exposes every route, `/_server-actions` too, protected only by the secret.

Check the file by running `npx azine template --json --yes` again: it prints an `error` if azine
cannot read it. Without `--app` it adds no app to the file.

## 4. The shared secret

Outside Development the backend refuses every call without a secret. The Next.js runtime sends
`DOTNET_ACTIONS_SECRET`, so read the same variable in the backend's `AddServerActions`:

```csharp
options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"]
    ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
```

Never write the value in `azine.json`, a `Dockerfile`, `appsettings*.json` or a committed `.env` file.
Do not use `AllowCallsWithoutSecret` in its place.

## 5. The generated actions

The `web` build has no .NET SDK, so the generated TypeScript must be in git. From the project root,
with the .NET SDK on this machine:

```bash
dotnet run --project api -- generate-server-actions --check
```

If it fails, run it without `--check` and commit the result. Also check that `.gitignore` and
`.dockerignore` do not exclude the folder. If the project has CI, add the `--check` command to it.

## 6. What breaks on Azure

A new revision or a restart starts a new container. Look for these in the backend and tell the user
what you find, before deploying:

- **In-memory state** (a singleton with a list or a dictionary, `AddDistributedMemoryCache`,
  in-memory sessions, SQLite or other files on disk) is lost on every restart, and differs between
  replicas. It needs a database or another store outside the container. Until then, keep `api` at one
  replica.
- **Data Protection keys** are per container by default, so cookie sign-ins, antiforgery tokens and
  anything else protected stop being valid. azine has Container Apps keep the keys, for .NET 8 or later,
  **only if the `.csproj` of the backend is directly in its `path`**. If the `path` is a parent folder,
  the backend needs a
  [persisted key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview),
  or everyone is signed out by each deployment. Tell the user, and let them choose: deploy anyway, or
  add a key store first.
- **`UseHttpsRedirection`** can redirect the calls of `web`, which come over HTTP, and the runtime does
  not follow redirects. Remove it, or call it only in Development: the ingress of `web` already serves
  HTTPS.
- **A request times out after 240 seconds** at the ingress, so longer actions fail.
- **A proxy in front of `web`**, such as Azure Front Door, can change the host name. Next.js then
  rejects Server Actions until the public host is in `serverActions.allowedOrigins`.

Do not add a database or a key store unless the user asks.

## 7. Deploy

Deploying needs the user's Azure subscription, creates a public site and **costs money** while the
resources exist. **Ask before you do it**, and never log in on your own. The user needs Node.js 18 or
later, and an account or a service principal with the Owner role on the subscription or on a resource
group. With Owner on a resource group alone, they use that group and not a new one.

The user signs in, in their own terminal:

```bash
npx azine login
```

The simplest way is that they also run `npx azine deploy` there, from the folder of `azine.json`, and
answer its questions. It asks for the value of every variable in `azine.json`,
except `DOTNET_ACTIONS_URL`, which azine sets. `openssl rand -hex 32` makes the secret, and both apps
need the same one.

To run it for them, first put the secret in a file for each app, without printing it. Check that
`git check-ignore api/.env.azine web/.env.azine` prints both, and add them to `.gitignore` if not. Run
this once, because it replaces the files:

```bash
(umask 077; SECRET=$(openssl rand -hex 32)
for app in api web; do printf 'DOTNET_ACTIONS_SECRET=%s\n' "$SECRET" > $app/.env.azine; done)
```

- **Each file goes to the app whose `path` holds it**, the deepest one if several do, so no app gets the
  variables of the other. With `.` as the `path` of the backend, `api/.env.azine` still goes to it.
- If `azine.json` names other variables, **stop here and ask the user to add their values** to the same
  files, so that they do not pass through you: one `KEY='value'` per line, with `\$` for each `$`.

Then deploy. The first deployment takes every app in `azine.json`, and builds the files as they are in
the folder, committed or not:

```bash
npx azine deploy --json --env-file api/.env.azine --env-file web/.env.azine
```

With `--json`, azine asks nothing. It stops with an `error` before it changes anything, and its `hint`
says what to do. Repeat the deploy command with the flags it needs, and keep the earlier ones:

| `code` | What to do |
| --- | --- |
| `CHOICE_REQUIRED` | `details.missing` lists each choice with its flag, such as `--subscription`, `--resource-group`, `--environment` and `--registry`. Ask the user, and offer the name in `suggested`, or for `--resource-group` the existing group they are Owner of. Ask for the region too (`--region`). An `env-value` choice is a variable without a value: the user adds it to the file. |
| `CONFIRM_REQUIRED` | Show the user what `details.plan` creates. **Only after they agree**, add `--yes --confirm-prod`. |
| `AUTH_REQUIRED` | The user signs in with `npx azine login`. |
| `PROVIDER_NOT_REGISTERED` | Someone with rights on the whole subscription runs the command in the message, once. Then deploy again. |

- If the result has `"status": "running"`, the deployment goes on in the background. Wait for it with
  `npx azine status <deployId> --follow`.
- Once it succeeds, delete the two `.env.azine` files. Azure has the secret.
- Commit what you changed, with `azine.json` and `.gitignore`. Do not commit `azine.local.json`, which
  says where the app runs. Tell the user to keep a copy of it: without it, a deployment from another
  computer creates a second copy of the app. In a private repository, `npx azine template --undo` puts
  those details in `azine.json` instead.

### Afterwards

- **A new version:** `npx azine deploy --all`. It keeps the secret and the other variables.
- **A new secret:** the user runs `npx azine env set DOTNET_ACTIONS_SECRET --app myapp-api`, then the
  same for `myapp-web`. Actions fail until both have it.
- **Deploy on every push:** `npx azine ci init`, in a GitHub repository the user can push to. Ask
  whether pull requests get previews. They go in a second resource group, where the user needs the
  Owner role too, and `ci init` copies the production variables to them, which the code of a pull request
  can then read. For deployments of the default branch alone, add `--previews off`.
- **Delete everything:** the user runs `npx azine destroy` and confirms it. It deletes what azine created,
  and keeps a resource group and other resources that were there before.

## 8. Verify a call end to end

A successful deployment proves only that the apps started. Open the address of `myapp-web`, which the
deployment and `npx azine status` print, and use a page that runs an action, both one that
reads and one that changes something. Then check that the backend is private and read its logs, which
say `Mapped N server actions` when the container starts. This needs the Azure CLI, signed in by the user. The name of the resource group is in
`azine.local.json`:

```bash
az containerapp ingress show --name myapp-api --resource-group <group> --query external   # false
az containerapp logs show --name myapp-api --resource-group <group> --tail 100
```

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The backend is not running or is still starting (read its logs), or `DOTNET_ACTIONS_URL` is wrong. It must be `http://myapp-api`: this short name does not answer over `https://`. A value in `configureServerActions` overrides the variable: remove it. |
| `INVALID_SECRET`, or every call refused | The backend does not read `DOTNET_ACTIONS_SECRET`, or the two apps have different values. |
| `INVALID_RESPONSE` with status 301 or 307 | The backend redirects to HTTPS (`UseHttpsRedirection`), or `DOTNET_ACTIONS_URL` was set by hand to the full internal address with `http://`. |
| `INVALID_RESPONSE` with status 502, 503 or 404 | The container does not listen on `PORT`, or it keeps crashing: read its logs. |
| `ACTION_NOT_FOUND` | The committed TypeScript is stale. See step 5. |
| Signed out after a deployment, or data disappears | Step 6. |
| The build of `web` fails in a page that calls an action | The backend is not there during the build. Do not call actions from `generateStaticParams` or other build-time code. |
| The build in Azure is refused (`TasksOperationsNotAllowed`) | The subscription cannot build images in Azure, as with Azure for Students. Start Docker, and deploy with `--local`. |
