---
title: Security
description: Authorize in the C# action, keep the backend endpoint for the Next.js server only, and know what Next.js checks on the browser side.
---

## Authorize in the action

The C# method is the security boundary. Hiding a button is not security: anyone can call a Server Action with any arguments.

- Put `[Authorize]` on the class or the method. Its policies, roles, and schemes are evaluated before the arguments are read, and a failure is `UNAUTHORIZED` (401) or `FORBIDDEN` (403).
- `[AllowAnonymous]` on a method lifts the `[Authorize]` of its class.
- Read the user from `context.User`, and take only ids from the client. Check that the user owns what an id points to.
- `[Authorize]` needs `builder.Services.AddAuthorization()`.

ASP.NET Core authentication works as usual, because the browser's cookies and `Authorization` header are forwarded with every call. See [Cache, redirects and cookies](/effects/) for signing in from an action.

## The backend endpoint is for the Next.js server only

Browsers never call the backend. The Next.js server does, and it sends the shared secret in the `x-server-actions-secret` header.

- Outside Development the endpoint refuses calls without the secret. Set `ServerActionsOptions.SharedSecret` on the backend and the same value in `DOTNET_ACTIONS_SECRET` on the Next.js server.
- Outside Development and without a `SharedSecret`, every call fails with `INVALID_SECRET` (500), unless `AllowCallsWithoutSecret` is true. Only set that for a backend that nothing but the Next.js server can reach.
- The secret is compared in constant time.
- Keep the backend off the public internet where you can. [On Vercel](/deploying-to-vercel/), the backend runs as a private service.

## What Next.js already does

The generated functions are real Server Actions, so Next.js applies its own protections between the browser and the Next.js server: it compares the origin of the request with the host to stop cross-site calls, and it gives actions encrypted ids that change between builds.

## Errors

Unexpected exceptions are logged and answered with a generic `The action failed.` outside Development. Only `ServerActionException` and validation messages reach the caller as written. See [Errors and validation](/errors/).
