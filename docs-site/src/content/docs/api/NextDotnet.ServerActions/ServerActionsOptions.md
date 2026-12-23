---
title: "ServerActionsOptions"
description: "Options of the server actions."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionsOptions"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionsOptions"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public sealed class ServerActionsOptions
```


Options of the server actions.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L8)

## Properties

<a id="NextDotnet_ServerActions_ServerActionsOptions_AllowCallsWithoutSecret_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_AllowCallsWithoutSecret"></a>

### AllowCallsWithoutSecret


```csharp
public bool AllowCallsWithoutSecret { get; set; }
```


Accepts calls without a secret outside Development. Only for backends that nothing but the
Next.js server can reach.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L31)

<a id="NextDotnet_ServerActions_ServerActionsOptions_Assemblies_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_Assemblies"></a>

### Assemblies


```csharp
public IList<Assembly> Assemblies { get; }
```


The assemblies scanned for [ServerActionAttribute](/api/NextDotnet.ServerActions/ServerActionAttribute/). When empty, the entry
assembly is scanned.

**Value:** [IList&lt;Assembly&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ilist-1)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L14)

<a id="NextDotnet_ServerActions_ServerActionsOptions_JsonSerializerOptions_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_JsonSerializerOptions"></a>

### JsonSerializerOptions


```csharp
public JsonSerializerOptions JsonSerializerOptions { get; }
```


How arguments and results are serialized. The generated TypeScript types follow its naming
policy, and expect enums as strings.

**Value:** [JsonSerializerOptions](https://learn.microsoft.com/dotnet/api/system.text.json.jsonserializeroptions)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L50)

<a id="NextDotnet_ServerActions_ServerActionsOptions_MaxRequestBodySize_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_MaxRequestBodySize"></a>

### MaxRequestBodySize


```csharp
public long? MaxRequestBodySize { get; set; }
```


The largest request body accepted, in bytes. Null keeps the server's limit.

**Value:** [long?](https://learn.microsoft.com/dotnet/api/system.int64)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L44)

<a id="NextDotnet_ServerActions_ServerActionsOptions_RoutePrefix_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_RoutePrefix"></a>

### RoutePrefix


```csharp
public string RoutePrefix { get; set; }
```


The path the Next.js server posts actions to.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L17)

<a id="NextDotnet_ServerActions_ServerActionsOptions_RuntimeModule_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_RuntimeModule"></a>

### RuntimeModule


```csharp
public string RuntimeModule { get; set; }
```


The module the generated code imports its runtime from.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L41)

<a id="NextDotnet_ServerActions_ServerActionsOptions_SharedSecret_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_SharedSecret"></a>

### SharedSecret


```csharp
public string? SharedSecret { get; set; }
```


A secret shared with the Next.js server (its `DOTNET_ACTIONS_SECRET` variable). The
endpoint is meant to be called by the Next.js server only, never by browsers: outside the
Development environment calls are refused unless a secret is set, or
[AllowCallsWithoutSecret](#NextDotnet_ServerActions_ServerActionsOptions_AllowCallsWithoutSecret) is true.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L25)

<a id="NextDotnet_ServerActions_ServerActionsOptions_TypeScriptOutputDirectory_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_TypeScriptOutputDirectory"></a>

### TypeScriptOutputDirectory


```csharp
public string? TypeScriptOutputDirectory { get; set; }
```


The directory the TypeScript functions are written to when the app starts in the
Development environment, relative to the content root. Usually a folder of the Next.js app
such as `../web/src/actions`. Null turns it off.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L38)

## Methods

<a id="NextDotnet_ServerActions_ServerActionsOptions_AddActionsFromAssemblyOf_"></a>
<a id="NextDotnet_ServerActions_ServerActionsOptions_AddActionsFromAssemblyOf__1"></a>

### `AddActionsFromAssemblyOf<T>()`


```csharp
public ServerActionsOptions AddActionsFromAssemblyOf<T>()
```


Scans the assembly of a type for actions.

**Type parameters**

| Name | Description |
| --- | --- |
| `T` |  |

**Returns:** [ServerActionsOptions](./)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsOptions.cs#L57)
