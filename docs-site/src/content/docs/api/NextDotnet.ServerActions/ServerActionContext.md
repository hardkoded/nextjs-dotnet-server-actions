---
title: "ServerActionContext"
description: "The Next.js side of a running action. Add it as a parameter of an action method to revalidate caches, refresh the page or redirect. The calls are recorded an..."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionContext"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionContext"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public sealed class ServerActionContext
```


The Next.js side of a running action. Add it as a parameter of an action method to revalidate
caches, refresh the page or redirect. The calls are recorded and applied by the Next.js server
once the action returns.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L29)

## Properties

<a id="NextDotnet_ServerActions_ServerActionContext_HttpContext_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_HttpContext"></a>

### HttpContext


```csharp
public HttpContext HttpContext { get; }
```


The request sent by the Next.js server. It carries the cookies and the `Authorization`
header of the browser request, and cookies appended to its response are set in the browser.

**Value:** [HttpContext](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.http.httpcontext)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L39)

<a id="NextDotnet_ServerActions_ServerActionContext_User_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_User"></a>

### User


```csharp
public ClaimsPrincipal User { get; }
```


The user of the request.

**Value:** [ClaimsPrincipal](https://learn.microsoft.com/dotnet/api/system.security.claims.claimsprincipal)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L42)

## Methods

<a id="NextDotnet_ServerActions_ServerActionContext_Redirect_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_Redirect_System_String_NextDotnet_ServerActions_RedirectKind_"></a>

### Redirect(string, RedirectKind)


```csharp
[DoesNotReturn]
public void Redirect(string url, RedirectKind kind = RedirectKind.Push)
```


Same as `redirect` from `next/navigation`. Like in Next.js, it stops the action:
code after the call does not run. Revalidate before redirecting.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `url` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `kind` | [RedirectKind](/api/NextDotnet.ServerActions/RedirectKind/) |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L64)

<a id="NextDotnet_ServerActions_ServerActionContext_Refresh_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_Refresh"></a>

### Refresh()


```csharp
public void Refresh()
```


Same as `refresh` from `next/cache`: re-renders the current route.

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L58)

<a id="NextDotnet_ServerActions_ServerActionContext_RevalidatePath_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_RevalidatePath_System_String_System_Nullable_NextDotnet_ServerActions_RevalidateKind__"></a>

### RevalidatePath(string, RevalidateKind?)


```csharp
public void RevalidatePath(string path, RevalidateKind? kind = null)
```


Same as `revalidatePath` from `next/cache`.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `path` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `kind` | `RevalidateKind?` |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L47)

<a id="NextDotnet_ServerActions_ServerActionContext_RevalidateTag_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_RevalidateTag_System_String_System_String_"></a>

### RevalidateTag(string, string)


```csharp
public void RevalidateTag(string tag, string profile = "max")
```


Same as `revalidateTag` from `next/cache`: stale-while-revalidate.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `tag` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `profile` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L51)

<a id="NextDotnet_ServerActions_ServerActionContext_UpdateTag_"></a>
<a id="NextDotnet_ServerActions_ServerActionContext_UpdateTag_System_String_"></a>

### UpdateTag(string)


```csharp
public void UpdateTag(string tag)
```


Same as `updateTag` from `next/cache`: expires the tag immediately.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `tag` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L55)
