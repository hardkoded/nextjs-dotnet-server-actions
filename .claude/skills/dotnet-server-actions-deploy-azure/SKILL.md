---
name: dotnet-server-actions-deploy-azure
description: Deploy to Azure Container Apps an app built with NextDotnet.ServerActions, a Next.js frontend plus its ASP.NET Core backend, with the backend on internal ingress. Use when asked to deploy, host or publish such an app on Azure, to write its Bicep files or Dockerfiles for Azure, or when its Server Actions fail on Azure with BACKEND_UNREACHABLE, INVALID_SECRET or INVALID_RESPONSE.
---

# Deploy to Azure

The app deploys as **two container apps in one Container Apps environment**:

| Container app | What | Reachable from |
| --- | --- | --- |
| `<name>-web` | The Next.js app. | The internet. |
| `<name>-api` | The ASP.NET Core backend, on internal ingress. | Apps in the same environment only. |

The Bicep template sets `DOTNET_ACTIONS_URL` on `web` to the internal HTTPS address of `api`, which
the runtime already reads, and `DOTNET_ACTIONS_SECRET` on both. If something here does not match
what Azure does, check https://learn.microsoft.com/azure/container-apps/.

Use another Azure service only if the user asks for it. On App Service, keeping the backend private
takes a private endpoint, VNet integration and a private DNS zone.

## 1. Look at the app

Find these first, and use them in place of `web/`, `api/` and `Api.csproj` below:

- The folder of the Next.js app (the one with `next.config.*`), its package manager, and whether it
  has a `public` folder.
- The folder and `.csproj` of the backend, its target framework (`net8.0`, `net10.0`, ...), and
  every `ProjectReference` in it.
- The variables both halves need at run time, such as connection strings and API keys.
- A name for the resources: 3 to 20 lowercase letters and numbers, starting with a letter. It
  replaces `myapp` below.

If there is already a `Dockerfile`, a `.dockerignore` or `infra` folder (the app may deploy to
Vercel too), edit what is there. Do not replace it.

## 2. The backend's `Dockerfile`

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
CMD ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet Api.dll"]
```

Next to it, `.dockerignore`:

```
**/bin
**/obj
**/.env*
```

- The DLL is named after the project, unless the `.csproj` sets `AssemblyName`.
- **The build only sees the folder you give it.** If the backend references projects outside its
  folder, or uses `Directory.Build.props`, `Directory.Packages.props`, `global.json` or
  `nuget.config` from a parent folder, build from the folder that holds all of them: put the
  `Dockerfile` and `.dockerignore` there, and publish the backend by its path. If the Next.js app
  builds from that folder too, follow "When the build needs a parent folder" below.

## 3. The Next.js app's `Dockerfile`

In `next.config.ts`, add the line below to the existing config, unless it already sets
`output: 'standalone'`. Other builds, such as Vercel's, stay as they are.

```ts
output: process.env.NEXT_OUTPUT === 'standalone' ? 'standalone' : undefined,
```

`Dockerfile`, in the Next.js folder. Use the Node.js version of the app, and delete the line that
copies `public` if there is no such folder:

```dockerfile
FROM node:22-slim AS build
WORKDIR /app
COPY package.json package-lock.json ./
RUN npm ci
COPY . .
ENV NEXT_OUTPUT=standalone NEXT_TELEMETRY_DISABLED=1
RUN npm run build

FROM node:22-slim
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 PORT=3000 HOSTNAME=0.0.0.0
# Owned by node: Next.js writes its cache under .next at run time.
COPY --from=build --chown=node:node /app/.next/standalone ./
COPY --from=build --chown=node:node /app/.next/static ./.next/static
COPY --from=build --chown=node:node /app/public ./public
USER node
CMD ["node", "server.js"]
```

Next to it, `.dockerignore`. Without it, the local `.env.local`, with its secret, goes into the image:

```
node_modules/
.next/
.env*
*.tsbuildinfo
```

- With pnpm, Yarn or Bun, copy its lockfile and install with it instead of `npm ci`.
- In a monorepo (the lockfile is in a parent folder), follow "When the build needs a parent folder"
  below.
- `NEXT_PUBLIC_*` variables are read during the build, not at run time: pass them with `ARG` and
  `--build-arg`. If the build needs a committed `.env.production`, add `!.env.production` to
  `.dockerignore`, or `!**/.env.production` if the build starts in a parent folder.

### When the build needs a parent folder

If either half needs files from a parent folder, build it from that folder. When both halves build
from the same folder, they cannot both have a file named `Dockerfile` there: name them
`Dockerfile.api` and `Dockerfile.web`, with one `.dockerignore` for both. Its patterns need `**/`,
because without it they match only at the top of the folder, and `web/.env.local`, with its secret,
would be uploaded and copied into the build:

```
**/bin
**/obj
**/node_modules
**/.next
**/.env*
**/*.tsbuildinfo
```

For an npm workspace whose app is in `web/`, `Dockerfile.web` is:

```dockerfile
FROM node:22-slim AS build
WORKDIR /app
# Everything, because npm needs the package.json of every workspace.
COPY . .
RUN npm ci
ENV NEXT_OUTPUT=standalone NEXT_TELEMETRY_DISABLED=1
# If the app imports other workspaces that have their own build, run it first.
RUN npm run build -w web

FROM node:22-slim
WORKDIR /app
ENV NODE_ENV=production NEXT_TELEMETRY_DISABLED=1 PORT=3000 HOSTNAME=0.0.0.0
# The standalone output keeps the path of the app under the folder of the lockfile.
COPY --from=build --chown=node:node /app/web/.next/standalone ./
COPY --from=build --chown=node:node /app/web/.next/static ./web/.next/static
COPY --from=build --chown=node:node /app/web/public ./web/public
USER node
CMD ["node", "web/server.js"]
```

- Delete the `public` line if there is no such folder.
- If `server.js` is not at `.next/standalone/web/server.js`, Next.js picked another root: set
  `outputFileTracingRoot` in `next.config.ts` to the folder of the lockfile.
- Pass the file and the folder to every build, in steps 8 and 9:
  `docker build -f Dockerfile.api -t myapp-api .` and `docker build -f Dockerfile.web -t myapp-web .`,
  then `az acr build --registry $REGISTRY --image api:$TAG --file Dockerfile.api .` and the same for
  `web`.

## 4. The Bicep files

Two files in `infra/azure`, at the root of the project: the registry must exist before the images can
be pushed, and the images before the apps. Change `myapp` in **both**.

`registry.bicep`:

```bicep
@minLength(3)
@maxLength(20)
param name string = 'myapp'

param location string = resourceGroup().location

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: '${name}${uniqueString(resourceGroup().id)}'
  location: location
  sku: { name: 'Basic' }
  properties: { adminUserEnabled: false }
}

resource pullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' = {
  name: '${name}-pull'
  location: location
}

var acrPullRole = subscriptionResourceId('Microsoft.Authorization/roleDefinitions', '7f951dda-4ed3-4680-a7ca-43fe172d538d')

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, pullIdentity.id, acrPullRole)
  scope: registry
  properties: {
    principalId: pullIdentity.properties.principalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: acrPullRole
  }
}

output registryName string = registry.name
```

`apps.bicep`:

```bicep
@minLength(3)
@maxLength(20)
param name string = 'myapp'

param location string = resourceGroup().location

@description('The tag of the "web" and "api" images in the registry. A new tag makes a new revision.')
param tag string

@description('The secret the Next.js server sends to the backend with every action.')
@secure()
@minLength(32)
param sharedSecret string

@description('Replicas of the Next.js app that are always running. 0 saves money and adds a cold start.')
@minValue(0)
param webMinReplicas int = 1

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' existing = {
  name: '${name}${uniqueString(resourceGroup().id)}'
}

resource pullIdentity 'Microsoft.ManagedIdentity/userAssignedIdentities@2023-01-31' existing = {
  name: '${name}-pull'
}

resource logs 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: '${name}-logs'
  location: location
  properties: { sku: { name: 'PerGB2018' } }
}

resource environment 'Microsoft.App/managedEnvironments@2025-01-01' = {
  name: '${name}-env'
  location: location
  properties: {
    appLogsConfiguration: {
      destination: 'log-analytics'
      logAnalyticsConfiguration: {
        customerId: logs.properties.customerId
        sharedKey: logs.listKeys().primarySharedKey
      }
    }
  }
}

var identity = {
  type: 'UserAssigned'
  userAssignedIdentities: { '${pullIdentity.id}': {} }
}
var registries = [{ server: registry.properties.loginServer, identity: pullIdentity.id }]
var secrets = [{ name: 'dotnet-actions-secret', value: sharedSecret }]
var secretVariable = { name: 'DOTNET_ACTIONS_SECRET', secretRef: 'dotnet-actions-secret' }

// A preview API version: the generally available ones do not have runtime.dotnet yet.
resource api 'Microsoft.App/containerApps@2025-10-02-preview' = {
  name: '${name}-api'
  location: location
  identity: identity
  properties: {
    environmentId: environment.id
    configuration: {
      // Internal ingress: only apps in this environment can call it.
      ingress: { external: false, targetPort: 8080 }
      registries: registries
      secrets: secrets
      // Container Apps keeps the ASP.NET Core Data Protection keys.
      runtime: { dotnet: { autoConfigureDataProtection: true } }
    }
    template: {
      containers: [
        {
          name: 'api'
          image: '${registry.properties.loginServer}/api:${tag}'
          env: [{ name: 'PORT', value: '8080' }, secretVariable]
          resources: { cpu: json('0.25'), memory: '0.5Gi' }
        }
      ]
      // One replica. Raise maxReplicas only if the backend keeps no state in memory or on disk.
      scale: { minReplicas: 1, maxReplicas: 1 }
    }
  }
}

resource web 'Microsoft.App/containerApps@2025-01-01' = {
  name: '${name}-web'
  location: location
  identity: identity
  properties: {
    environmentId: environment.id
    configuration: {
      ingress: { external: true, targetPort: 3000 }
      registries: registries
      secrets: secrets
    }
    template: {
      containers: [
        {
          name: 'web'
          image: '${registry.properties.loginServer}/web:${tag}'
          env: [
            // HTTPS: the ingress redirects HTTP, and the runtime does not follow redirects.
            { name: 'DOTNET_ACTIONS_URL', value: 'https://${api.properties.configuration.ingress.fqdn}' }
            secretVariable
          ]
          resources: { cpu: json('0.5'), memory: '1Gi' }
        }
      ]
      scale: { minReplicas: webMinReplicas, maxReplicas: 3 }
    }
  }
}

output webUrl string = 'https://${web.properties.configuration.ingress.fqdn}'
```

- Add the app's other variables to the `env` of the app that reads them. A secret one is a
  `@secure()` parameter with an entry in `secrets`, like `sharedSecret`. Never write its value in a file.
- **Add no external ingress to `api`**, so browsers reach the backend only through Server Actions. If
  it also serves public routes (a REST API, webhooks, an OAuth callback), ask first: external ingress
  exposes every route, `/_server-actions` too, protected only by the secret.

## 5. The shared secret

Outside Development the backend refuses every call without a secret. The Next.js runtime sends
`DOTNET_ACTIONS_SECRET`, so read the same variable in the backend's `AddServerActions`:

```csharp
options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"]
    ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
```

Never write the value in a Bicep file, a parameters file, a `Dockerfile`, `appsettings*.json` or a
committed `.env` file. Do not use `AllowCallsWithoutSecret` in its place.

## 6. The generated actions

The `web` image has no .NET SDK, so the generated TypeScript must be in git. From the project root:

```bash
dotnet run --project api -- generate-server-actions --check
```

If it fails, run it without `--check` and commit the result. Also check that `.gitignore` and
`.dockerignore` do not exclude the folder. If the project has CI, add the `--check` command to it.

## 7. What breaks on Azure

A new revision or a restart starts a new container. Look for these in the backend and tell the user
what you find, before deploying:

- **In-memory state** (a singleton with a list or a dictionary, `AddDistributedMemoryCache`,
  in-memory sessions, SQLite or other files on disk) is lost on every restart, and differs between
  replicas. It needs a database or another store outside the container. Until then, keep `api` at one
  replica, as the template does.
- **Data Protection keys** are per container by default, so cookie sign-ins, antiforgery tokens and
  anything else protected stop being valid. `autoConfigureDataProtection` in `apps.bicep` covers
  this. If the backend already
  [persists its key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview),
  remove the `runtime` block and use a generally available API version.
- **A request times out after 240 seconds** at the ingress, so longer actions fail.
- **A proxy in front of `web`**, such as Azure Front Door, can change the host name. Next.js then
  rejects Server Actions until the public host is in `serverActions.allowedOrigins`.

Do not add a database or a key store unless the user asks.

## 8. Test locally

With Docker running, build both images and run them together:

```bash
docker build -t myapp-api api
docker build -t myapp-web web
docker network create myapp
docker run -d --name myapp-api --network myapp -e PORT=8080 -e DOTNET_ACTIONS_SECRET=dev-secret myapp-api
docker run -d --name myapp-web --network myapp -p 3000:3000 \
  -e DOTNET_ACTIONS_URL=http://myapp-api:8080 -e DOTNET_ACTIONS_SECRET=dev-secret myapp-web
```

Open http://localhost:3000 and run an action. Then clean up:
`docker rm -f myapp-web myapp-api && docker network rm myapp`. Without Docker, skip this step and
say so: `az acr build` builds the images in Azure.

## 9. Deploy

Deploying needs the user's Azure subscription, creates a public site and **costs money** while the
resources exist. **Ask before you do it**, and never log in on your own. The user needs the
[Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) and a role that can assign roles
(Owner, or Contributor plus User Access Administrator). Once they agree, ask for the region, and run
in Bash from the project root:

```bash
az login                                                   # the user completes it in the browser
az account show                                            # confirm the subscription with the user
az group exists --name myapp
```

If it prints `true`, list what is in the group (`az resource list --resource-group myapp --output
table`). Unless it is an earlier deployment of this app, use another name, or ask the user: the
templates would update any resource that has the same name. Only then create the group and the
registry:

```bash
az group create --name myapp --location eastus
az provider register --namespace Microsoft.App --wait
az provider register --namespace Microsoft.ContainerRegistry --wait
az provider register --namespace Microsoft.OperationalInsights --wait
REGISTRY=$(az deployment group create --resource-group myapp --name registry \
  --template-file infra/azure/registry.bicep \
  --query properties.outputs.registryName.value --output tsv)
```

Commit first, so the tag names what is deployed (an unchanged tag makes no new revision). Then build
and create the apps in one shell, so the variables stay set:

```bash
REGISTRY=$(az deployment group show --resource-group myapp --name registry \
  --query properties.outputs.registryName.value --output tsv)
TAG=$(git rev-parse --short HEAD)
az acr build --registry $REGISTRY --image api:$TAG api
az acr build --registry $REGISTRY --image web:$TAG web
# Keep the secret of an earlier deployment, or make one for the first. If Azure cannot be read,
# SECRET stays empty and the deployment is rejected, instead of changing the secret.
SECRET=
APP=$(az resource list --resource-group myapp --resource-type Microsoft.App/containerApps \
  --query "[?name=='myapp-web'].name" --output tsv) &&
if [ -n "$APP" ]; then
  SECRET=$(az containerapp secret show --name myapp-web --resource-group myapp \
    --secret-name dotnet-actions-secret --query value --output tsv)
else
  SECRET=$(openssl rand -hex 32)
fi
az deployment group create --resource-group myapp \
  --template-file infra/azure/apps.bicep \
  --parameters tag=$TAG sharedSecret=$SECRET \
  --query properties.outputs.webUrl.value --output tsv
```

- Do not print the secret.
- A changed secret reaches the running containers only after a new revision or a restart.
- To delete everything: `az group delete --name myapp`. Ask before that too, and check first that
  the group holds nothing else.

## 10. Verify a call end to end

A successful deployment proves only that the resources exist. Open the address it printed and use a
page that runs an action, both one that reads and one that changes something. Then check that the
backend is private and read its logs, which say `Mapped N server actions` when the container starts:

```bash
az containerapp ingress show --name myapp-api --resource-group myapp --query external   # false
az containerapp logs show --name myapp-api --resource-group myapp --tail 100
```

| Symptom | Cause |
| --- | --- |
| `BACKEND_UNREACHABLE` | The backend is not running (read its logs), or `DOTNET_ACTIONS_URL` is wrong. A value in `configureServerActions` overrides the variable: remove it. |
| `INVALID_SECRET`, or every call refused | The backend does not read `DOTNET_ACTIONS_SECRET`, or one app still runs with an older secret. |
| `INVALID_RESPONSE` with status 301 or 307 | `DOTNET_ACTIONS_URL` uses `http://`, or the backend redirects (`UseHttpsRedirection`). The ingress ends TLS, so the backend must not redirect. |
| `INVALID_RESPONSE` with status 502, 503 or 404 | The container does not listen on the `targetPort` of its app, or it keeps crashing: read its logs. |
| `ACTION_NOT_FOUND` | The committed TypeScript is stale. See step 6. |
| Signed out after a deployment, or data disappears | Step 7. |
| The build of `web` fails in a page that calls an action | The backend is not there during the build. Do not call actions from `generateStaticParams` or other build-time code. |
| `az acr build` fails with `TasksOperationsNotAllowed` | The subscription cannot use ACR Tasks. Build with `docker build --platform linux/amd64`, then `az acr login` and `docker push`. |
