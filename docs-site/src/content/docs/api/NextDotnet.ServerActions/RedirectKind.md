---
title: "RedirectKind"
description: "How a redirect changes the browser history."
editUrl: false
prev: false
next: false
sidebar:
  label: "RedirectKind"
  hidden: true
---

<a id="NextDotnet_ServerActions_RedirectKind"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public enum RedirectKind
```


How a redirect changes the browser history.

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L7)

## Fields

<a id="NextDotnet_ServerActions_RedirectKind_Push"></a>

### Push


```csharp
Push = 0
```


Adds a history entry.

**Value:** [RedirectKind](./)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L10)

<a id="NextDotnet_ServerActions_RedirectKind_Replace"></a>

### Replace


```csharp
Replace = 1
```


Replaces the current history entry.

**Value:** [RedirectKind](./)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionContext.cs#L12)
