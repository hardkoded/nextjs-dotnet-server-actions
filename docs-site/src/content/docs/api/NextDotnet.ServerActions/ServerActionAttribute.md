---
title: "ServerActionAttribute"
description: "Marks a public method as a server action. A typed 'use server' TypeScript function is generated for it, so it can be used from React exactly like a Next.js S..."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionAttribute"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionAttribute"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
[AttributeUsage(AttributeTargets.Method)]
public sealed class ServerActionAttribute : Attribute
```


Marks a public method as a server action. A typed `'use server'` TypeScript function is
generated for it, so it can be used from React exactly like a Next.js Server Action.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object) → [Attribute](https://learn.microsoft.com/dotnet/api/system.attribute)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L7)

## Properties

<a id="NextDotnet_ServerActions_ServerActionAttribute_Name_"></a>
<a id="NextDotnet_ServerActions_ServerActionAttribute_Name"></a>

### Name


```csharp
public string? Name { get; set; }
```


Overrides the generated TypeScript function name. Defaults to the method name in camelCase
(without an `Async` suffix).

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L14)
