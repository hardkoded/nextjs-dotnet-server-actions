---
title: Deploying to Azure with azine
description: Deploy a Next.js app and its ASP.NET Core backend to Azure Container Apps with the azine command-line tool, without writing Bicep.
---

The repository deploys to [Azure Container Apps](https://learn.microsoft.com/azure/container-apps/overview) with [azine](https://azine.dev), a command-line tool, as two container apps in one environment, declared in [`azine.json`](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/azine.json):

| Container app | What | Reachable from |
| --- | --- | --- |
| `nextdotnet-web` | The Next.js app, built from `demo/web/Dockerfile`. | The internet. |
| `nextdotnet-api` | The ASP.NET Core backend, built from `demo/api/Dockerfile`. | Apps in the same environment only. |

The backend has [internal ingress](https://learn.microsoft.com/azure/container-apps/ingress-overview), so browsers reach it only through Server Actions. The apps are set up with:

- `DOTNET_ACTIONS_URL` on `web`, the internal address of `api`. azine fills it in.
- `DOTNET_ACTIONS_SECRET` on both apps, a value you choose. azine stores it as a [Container Apps secret](https://learn.microsoft.com/azure/container-apps/manage-secrets).
- [Data Protection for .NET](https://learn.microsoft.com/azure/container-apps/dotnet-overview) on `api`, so a sign-in stays valid across restarts and new revisions. azine turns it on.

The first deployment also creates the resources the apps run on: a resource group, a container registry, a Log Analytics workspace, the environment, and the identities that pull the images. These resources cost money while they exist.

This is the same setup as the Bicep files in [`infra/azure`](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/infra/azure). To use those instead, see [Deploying to Azure](/deploying-to-azure/).

## With a coding agent

The [`dotnet-server-actions-deploy-azine` skill](https://github.com/hardkoded/nextjs-dotnet-server-actions/tree/main/.claude/skills/dotnet-server-actions-deploy-azine) teaches an agent to deploy your own app this way: it writes `azine.json` for your folders, sets up the secret, and checks a call end to end. Copy the `.claude/skills/dotnet-server-actions-deploy-azine` folder into your app.

## Steps

You need [Node.js](https://nodejs.org) 18 or later, and an account or a service principal with the Owner role on an Azure subscription or on a resource group. Run the commands in a clone of the repository.

1. Sign in:

   ```bash
   npx azine login
   ```

   To use your own account, choose `browser`, or `az` if you are signed in to the Azure CLI. To use a service principal, choose `service principal`, and enter its tenant, its client ID and its certificate or secret.

2. Deploy:

   ```bash
   npx azine deploy
   ```

   The names do not have to match the ones here: press Enter to take what azine suggests, or type your own.

   | Question | Answer |
   | --- | --- |
   | Subscription | The one to deploy to. Not asked if you have only one. |
   | Project name | `nextdotnet`. The suggested names below come from it. |
   | Resource group | The one you are Owner of, or a new one, such as `rg-nextdotnet`. |
   | Container Apps environment | A new one, such as `cae-nextdotnet`. |
   | Region | One near you. Asked for a new resource group. |
   | Container registry | A new one, such as `crnextdotnet`. |
   | Build the image | `In Azure`, or `On this machine` with Docker. |
   | `DOTNET_ACTIONS_SECRET` | A long random string, the same for both apps. `openssl rand -hex 32` makes one. The Next.js server sends it with every action, and the backend refuses calls without it. |
   | Set up GitHub Actions? | `No`, or see [Deploy on every push](#deploy-on-every-push). Asked only in a repository you can push to. |

3. Check the plan, which lists what azine will create, and answer yes. Then open the address this prints for `nextdotnet-web`.

To deploy a new version, run `npx azine deploy --all`, which keeps the secret of the first deployment.

To delete everything: `npx azine destroy`.

## Deploy on every push

You need a GitHub repository of your own, such as a fork, and the [GitHub CLI](https://cli.github.com) signed in to it (`gh auth login`). In a fork, first turn on workflows in the **Actions** tab. You also need the Owner role on the resource group of the deployment.

After the first deployment, run:

```bash
npx azine ci init
```

Commit and push the files it names. From then on, a push to the default branch deploys the demo.

It also asks whether each pull request gets a preview: its own `web` and `api`, removed when the pull request closes. If you want them, keep `DOTNET_ACTIONS_SECRET` selected for both apps. Previews go in a second resource group, `rg-nextdotnet-preview`. azine creates it if you are Owner of the subscription. If not, ask for the group to be created, with the Owner role on it for you.

## What to know

- **Keep `azine.local.json`.** The first deployment writes it, and git ignores it. It says where your copy runs, and holds no secrets. Without it, a deployment from another computer creates a second copy.
- **The demo keeps its todos in memory**, so `api` runs exactly one replica and the todos reset when it restarts. A real app needs a database; then raise `maxReplicas`.
- **Both apps keep one replica running**, so the first request does not wait for a container to start. Previews scale to zero, so their first action can fail while `api` starts.
- **The address of the backend is `http://nextdotnet-api`**, not `https://` as with the Bicep files. It is the [short name](https://learn.microsoft.com/azure/container-apps/connect-apps) of the app, which works only inside the environment and only over HTTP. The Bicep files use the full address of the app, which redirects HTTP to HTTPS, so they need `https://`. Either way, the call stays inside the environment.
- **Both apps need the same secret.** To change it, run `npx azine env set DOTNET_ACTIONS_SECRET --app nextdotnet-api`, then the same for `nextdotnet-web`. Actions fail until both have the new one.
