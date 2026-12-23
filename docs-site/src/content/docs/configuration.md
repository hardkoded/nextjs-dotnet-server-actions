---
title: Configuration
description: ServerActionsOptions on the backend, and the environment variables and configureServerActions on the Next.js server.
---

## Backend: ServerActionsOptions

Set the options in `AddServerActions`:

```csharp
builder.Services.AddServerActions(options =>
{
    options.TypeScriptOutputDirectory = "../web/src/actions";
    options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"];
    options.AddActionsFromAssemblyOf<TodoActions>();
});
```

| Option | Default | |
| --- | --- | --- |
| `Assemblies` | Empty | The assemblies scanned for `[ServerAction]`. When empty, the entry assembly. Add with `AddActionsFromAssemblyOf<T>()`. |
| `RoutePrefix` | `/_server-actions` | The path the Next.js server posts actions to. |
| `SharedSecret` | `null` | The secret shared with the Next.js server. Required outside Development. |
| `AllowCallsWithoutSecret` | `false` | Accepts calls without a secret outside Development. |
| `TypeScriptOutputDirectory` | `null` | Where the TypeScript is written when the app starts in Development, relative to the content root. `null` turns it off. |
| `RuntimeModule` | `@hardkoded/nextjs-dotnet-server-actions` | The module the generated code imports. |
| `MaxRequestBodySize` | `null` | The largest request body, in bytes. `null` keeps the server's limit. |
| `JsonSerializerOptions` | Web defaults, enums as strings, nulls omitted | How arguments and results are serialized. The generated types follow its naming policy. |

`MapServerActions()` maps the endpoint, and returns its `IEndpointConventionBuilder`. The endpoint is excluded from API descriptions and from antiforgery.

The demo reads the secret from either `ServerActions:SharedSecret` or `DOTNET_ACTIONS_SECRET`, so one environment variable configures both sides of a deployment:

```csharp
options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"] ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
```

## Next.js: environment variables

| Variable | Default | |
| --- | --- | --- |
| `DOTNET_ACTIONS_URL` | `http://localhost:5000` | The origin of the backend. |
| `DOTNET_ACTIONS_SECRET` | None | The same value as `SharedSecret`. Required outside Development. |

## Next.js: configureServerActions

To set the configuration in code instead, call `configureServerActions` from `instrumentation.ts`:

```ts
// instrumentation.ts
import { configureServerActions } from '@hardkoded/nextjs-dotnet-server-actions/server'

export function register() {
  configureServerActions({
    url: process.env.BACKEND_URL,
    routePrefix: '/_server-actions',
    forwardHeaders: ['cookie', 'authorization', 'accept-language', 'user-agent', 'x-forwarded-for', 'x-tenant'],
  })
}
```

| Field | Default | |
| --- | --- | --- |
| `url` | `DOTNET_ACTIONS_URL`, then `http://localhost:5000` | The origin of the backend. |
| `secret` | `DOTNET_ACTIONS_SECRET` | The secret shared with the backend. |
| `routePrefix` | `/_server-actions` | Must match `RoutePrefix` on the backend. |
| `forwardHeaders` | `cookie`, `authorization`, `accept-language`, `user-agent`, `x-forwarded-for` | The headers of the browser request sent to the backend. A list replaces the default, so repeat the ones you keep. |
