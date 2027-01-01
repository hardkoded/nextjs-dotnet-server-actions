---
title: Deploying to Azure
description: Deploy a Next.js app and its ASP.NET Core backend to Azure Container Apps, with the backend reachable only by the Next.js server.
---

The repository deploys to [Azure Container Apps](https://learn.microsoft.com/azure/container-apps/overview) as two container apps in one environment, declared in two Bicep files in [`infra/azure`](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/infra/azure):

| Container app | What | Reachable from |
| --- | --- | --- |
| `nextdotnet-web` | The Next.js app, built from `demo/web/Dockerfile`. | The internet. |
| `nextdotnet-api` | The ASP.NET Core backend, built from `demo/api/Dockerfile`. | Apps in the same environment only. |

The backend has [internal ingress](https://learn.microsoft.com/azure/container-apps/ingress-overview), so browsers reach it only through Server Actions. The template also sets:

- `DOTNET_ACTIONS_URL` on `web`, to the internal HTTPS address of `api`.
- `DOTNET_ACTIONS_SECRET` on both apps, as a [Container Apps secret](https://learn.microsoft.com/azure/container-apps/manage-secrets).
- [Data Protection for .NET](https://learn.microsoft.com/azure/container-apps/dotnet-overview) on `api`, so a sign-in stays valid across restarts and new revisions.

`registry.bicep` creates a container registry and the identity that pulls from it. `apps.bicep` creates the rest: a Log Analytics workspace, the environment and the two apps. These resources cost money while they exist.

To deploy the same setup without Bicep, see [Deploying to Azure with azine](/deploying-to-azine/).

## With a coding agent

The [`dotnet-server-actions-deploy-azure` skill](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/.claude/skills/dotnet-server-actions-deploy-azure) teaches an agent to deploy your own app this way: it writes the Bicep files and Dockerfiles for your folders, sets up the secret, and checks a call end to end. Copy the `.claude/skills/dotnet-server-actions-deploy-azure` folder into your app.

## Steps

You need the [Azure CLI](https://learn.microsoft.com/cli/azure/install-azure-cli) and a subscription where you can assign roles (Owner, or Contributor plus User Access Administrator). Run the commands in a clone of the repository, in Bash.

1. Sign in, create a resource group, and register the providers the first time:

   ```bash
   az login
   az group create --name nextdotnet --location eastus
   az provider register --namespace Microsoft.App --wait
   az provider register --namespace Microsoft.ContainerRegistry --wait
   az provider register --namespace Microsoft.OperationalInsights --wait
   ```

2. Create the registry:

   ```bash
   REGISTRY=$(az deployment group create --resource-group nextdotnet --name registry \
     --template-file infra/azure/registry.bicep \
     --query properties.outputs.registryName.value --output tsv)
   ```

3. Build both images in the registry. This needs no local Docker:

   ```bash
   REGISTRY=$(az deployment group show --resource-group nextdotnet --name registry \
     --query properties.outputs.registryName.value --output tsv)
   TAG=$(git rev-parse --short HEAD)
   az acr build --registry $REGISTRY --image api:$TAG demo/api
   az acr build --registry $REGISTRY --image web:$TAG demo/web
   ```

4. Create the apps, and open the address this prints:

   ```bash
   # Keep the secret of an earlier deployment, or make one for the first. If Azure cannot be read,
   # SECRET stays empty and the deployment is rejected, instead of changing the secret.
   SECRET=
   APP=$(az resource list --resource-group nextdotnet --resource-type Microsoft.App/containerApps \
     --query "[?name=='nextdotnet-web'].name" --output tsv) &&
   if [ -n "$APP" ]; then
     SECRET=$(az containerapp secret show --name nextdotnet-web --resource-group nextdotnet \
       --secret-name dotnet-actions-secret --query value --output tsv)
   else
     SECRET=$(openssl rand -hex 32)
   fi
   az deployment group create --resource-group nextdotnet \
     --template-file infra/azure/apps.bicep \
     --parameters tag=$TAG sharedSecret=$SECRET \
     --query properties.outputs.webUrl.value --output tsv
   ```

To deploy a new version, commit and repeat steps 3 and 4, which keep the secret of the first deployment. If you change it, running revisions do not pick up the new one until you restart them or deploy a new tag.

To delete everything: `az group delete --name nextdotnet`.

## What to know

- **The generated actions must be committed.** The `web` image has no .NET SDK, so it cannot generate them. Check them in CI with `generate-server-actions --check`.
- **The demo keeps its todos in memory**, so `api` runs exactly one replica and the todos reset when it restarts. A real app needs a database; then raise `maxReplicas`.
- **Both apps keep one replica running**, so the first request does not wait for a container to start. `webMinReplicas=0` lets `web` scale to zero; `api` stays at one because of the in-memory state.
- **Use the `https://` address of the backend.** The ingress redirects HTTP to HTTPS, and the runtime does not follow redirects, so an action would fail with `INVALID_RESPONSE`.
- **A request times out after 240 seconds** at the ingress, which limits how long an action can run.
- **A proxy in front of `web`**, such as Azure Front Door, can change the host name. Next.js then rejects Server Actions until you list the public host in [`serverActions.allowedOrigins`](https://nextjs.org/docs/app/api-reference/config/next-config-js/serverActions#allowedorigins).
- **Data Protection uses a preview API version** (`2025-10-02-preview`), because the generally available ones do not have the setting yet. To manage the keys yourself instead, [persist the key ring](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/overview) in your app.

## For your own app

Copy `infra/azure` and the two Dockerfiles. Then:

- In the `Dockerfile` of the backend, change the project and DLL names.
- In `next.config.ts`, add `output: process.env.NEXT_OUTPUT === 'standalone' ? 'standalone' : undefined`, which the `Dockerfile` of the Next.js app relies on. If the app has a `public` folder, also copy it into the last stage: `COPY --from=build --chown=node:node /app/public ./public`.
- In `apps.bicep`, set the size and the number of replicas.

## Try the containers locally

```bash
docker build -t demo-api demo/api
docker build -t demo-web demo/web
docker network create demo
docker run -d --name demo-api --network demo -e PORT=8080 -e DOTNET_ACTIONS_SECRET=dev-secret demo-api
docker run --rm --network demo -p 3000:3000 -e DOTNET_ACTIONS_URL=http://demo-api:8080 -e DOTNET_ACTIONS_SECRET=dev-secret demo-web
```

Then open http://localhost:3000. To clean up: `docker rm -f demo-api && docker network rm demo`.
