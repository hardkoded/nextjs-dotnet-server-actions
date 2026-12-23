---
title: Cache, redirects and cookies
description: Call revalidatePath, revalidateTag, updateTag, refresh, and redirect from C#, and set cookies that reach the browser.
---

A C# method runs on the backend, but what it asks of Next.js runs on the Next.js server. `ServerActionContext` records those requests, and the runtime applies them once the action returns.

Take the context as a parameter, or in the constructor of the class:

```csharp
public sealed class PostActions(PostStore store, ServerActionContext context)
{
    [ServerAction]
    public void Publish(Guid id)
    {
        store.Publish(id);
        context.RevalidatePath("/posts");
        context.UpdateTag($"post-{id}");
    }
}
```

| C# | Next.js |
| --- | --- |
| `RevalidatePath(path, kind?)` | `revalidatePath(path, kind)`. `kind` is `RevalidateKind.Page` or `RevalidateKind.Layout`. |
| `RevalidateTag(tag, profile = "max")` | `revalidateTag(tag, profile)`: stale-while-revalidate. |
| `UpdateTag(tag)` | `updateTag(tag)`: expires the tag immediately. |
| `Refresh()` | `refresh()`: re-renders the current route. |
| `Redirect(url, kind = RedirectKind.Push)` | `redirect(url, type)`. |

The effects are applied in the order they were recorded, and a redirect last, because it throws.

`UpdateTag` and `Refresh` are Next.js 16 APIs. On Next.js 15, the runtime calls `revalidateTag(tag)` for `UpdateTag`, and `Refresh` only logs a warning.

## Redirect

Like `redirect()` in Next.js, `Redirect` stops the action: code after the call does not run. Revalidate before redirecting.

```csharp
[ServerAction]
public static async Task SignOut(ServerActionContext context)
{
    await context.HttpContext.SignOutAsync();
    context.Redirect("/login");
}
```

`RedirectKind.Replace` replaces the current history entry instead of adding one.

## Cookies

The Next.js server sends the browser's cookies with every call, and sets in the browser every cookie the action sets on its response, with its path, domain, expiry, `Secure`, `HttpOnly`, and `SameSite`. So ASP.NET Core cookie authentication works unchanged:

```csharp
[ServerAction]
public static async Task<ActionState<string>> SignIn(
    ActionState<string>? previous, [FormData] SignInForm form, ServerActionContext context)
{
    var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, form.Name!)], CookieAuthenticationDefaults.AuthenticationScheme);
    await context.HttpContext.SignInAsync(new ClaimsPrincipal(identity));

    context.Redirect("/");
    return ActionState.Success(form.Name!);
}
```

`HttpContext.Response.Cookies.Append` and `Delete` work the same way.

:::caution
Next.js sets cookies only while a Server Action or a route handler runs. When a server component calls a generated function to read data, the cookies the action sets are dropped, and the runtime logs a warning.
:::

## The user

`context.User` is the `ClaimsPrincipal` of the request, authenticated from the forwarded cookies and `Authorization` header. `context.HttpContext` is the request the Next.js server sent.
