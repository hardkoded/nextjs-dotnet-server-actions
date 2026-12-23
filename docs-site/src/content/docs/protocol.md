---
title: Wire protocol
description: The contract between the generated TypeScript and the ASP.NET Core endpoint. Only the Next.js server speaks it.
---

The contract between the generated TypeScript (through `callAction` of `@hardkoded/nextjs-dotnet-server-actions`) and the ASP.NET Core endpoint. Only the Next.js server speaks it; browsers never do. You need it only to write a client in another language, or to debug a call.

## Request

```
POST {DOTNET_ACTIONS_URL}/_server-actions/{group}/{name}
```

| Header | |
| --- | --- |
| `content-type` | `application/json`, or `multipart/form-data` when a form has files. |
| `x-server-actions-secret` | The shared secret. Required outside Development. |
| `cookie`, `authorization`, `accept-language`, `user-agent`, `x-forwarded-for` | Copied from the browser request. |

JSON body: `{"args": [...]}`, one item per client parameter, in order. Arguments left out at the
end take the default of the C# parameter.

A `FormData` argument is `{"$form": [[name, value], ...]}`, entries in order, where a value is a
string or `{"$file": n}`. Fields whose name starts with `$ACTION` (added by React) and empty file
inputs are dropped.

With files, the body is multipart: the field `args` holds the JSON array, and each file is a part
named `file`; `n` is its position among them.

## Response

Always JSON, `cache-control: no-store`.

Success, status 200:

```json
{ "result": <value or null>, "effects": [ ... ] }
```

Failure, status 4xx or 5xx:

```json
{ "error": { "code": "VALIDATION_FAILED", "message": "…", "fieldErrors": { "title": ["…"] } }, "effects": [] }
```

| Code | Status |
| --- | --- |
| `INVALID_ARGUMENTS` | 400 |
| `UNAUTHORIZED`, `INVALID_SECRET` (wrong or missing) | 401 |
| `FORBIDDEN` | 403 |
| `ACTION_NOT_FOUND` | 404 |
| `VALIDATION_FAILED` | 422 |
| `INTERNAL_ERROR`, `INVALID_SECRET` (backend has none configured) | 500 |
| any code of a `ServerActionException` | its status, 400 by default |

An action that returns `ActionState<T>` answers 200 with a failed state as its `result` for every
failure except `INTERNAL_ERROR`, `ACTION_NOT_FOUND` and `INVALID_SECRET`.

### Effects

Applied by `callAction` in order, redirect last because it throws:

```json
{ "type": "revalidatePath", "path": "/posts", "kind": "layout" }
{ "type": "revalidateTag", "tag": "posts", "profile": "max" }
{ "type": "updateTag", "tag": "post-1" }
{ "type": "refresh" }
{ "type": "redirect", "url": "/posts/1", "kind": "replace" }
```

### Cookies

Every `Set-Cookie` header of the response is parsed and set with `cookies().set(...)`, keeping
path, domain, expiry, `Secure`, `HttpOnly` and `SameSite`.
