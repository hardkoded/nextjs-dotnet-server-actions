---
title: "ServerActionsExtensions"
description: "Registers and maps the server actions."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionsExtensions"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionsExtensions"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public static class ServerActionsExtensions
```


Registers and maps the server actions.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsExtensions.cs#L6)

## Fields

<a id="NextDotnet_ServerActions_ServerActionsExtensions_GenerateCommand"></a>

### GenerateCommand


```csharp
public const string GenerateCommand = "generate-server-actions"
```


The command line argument that generates the TypeScript files and exits.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsExtensions.cs#L9)

## Methods

<a id="NextDotnet_ServerActions_ServerActionsExtensions_AddServerActions_"></a>
<a id="NextDotnet_ServerActions_ServerActionsExtensions_AddServerActions_Microsoft_Extensions_DependencyInjection_IServiceCollection_System_Action_NextDotnet_ServerActions_ServerActionsOptions__"></a>

### `AddServerActions(IServiceCollection, Action<ServerActionsOptions>?)`


```csharp
public static IServiceCollection AddServerActions(this IServiceCollection services, Action<ServerActionsOptions>? configure = null)
```


Adds the services of the server actions.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `services` | [IServiceCollection](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.iservicecollection) |  |
| `configure` | [Action&lt;ServerActionsOptions&gt;](https://learn.microsoft.com/dotnet/api/system.action-1) |  |

**Returns:** [IServiceCollection](https://learn.microsoft.com/dotnet/api/microsoft.extensions.dependencyinjection.iservicecollection)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsExtensions.cs#L12)

<a id="NextDotnet_ServerActions_ServerActionsExtensions_MapServerActions_"></a>
<a id="NextDotnet_ServerActions_ServerActionsExtensions_MapServerActions_Microsoft_AspNetCore_Routing_IEndpointRouteBuilder_"></a>

### MapServerActions(IEndpointRouteBuilder)


```csharp
public static IEndpointConventionBuilder MapServerActions(this IEndpointRouteBuilder endpoints)
```


Maps the endpoint the Next.js server posts actions to. In the Development environment it
also writes the TypeScript files to [TypeScriptOutputDirectory](/api/NextDotnet.ServerActions/ServerActionsOptions/#NextDotnet_ServerActions_ServerActionsOptions_TypeScriptOutputDirectory).

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `endpoints` | [IEndpointRouteBuilder](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.routing.iendpointroutebuilder) |  |

**Returns:** [IEndpointConventionBuilder](https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.builder.iendpointconventionbuilder)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsExtensions.cs#L32)

<a id="NextDotnet_ServerActions_ServerActionsExtensions_TryGenerateServerActions_"></a>
<a id="NextDotnet_ServerActions_ServerActionsExtensions_TryGenerateServerActions_Microsoft_Extensions_Hosting_IHost_System_String___"></a>

### TryGenerateServerActions(IHost, string[])


```csharp
public static bool TryGenerateServerActions(this IHost app, string[] args)
```


Generates the TypeScript files when the app was started with
`generate-server-actions [directory] [--check]`, and returns true: the app should then
exit instead of running. With `--check` nothing is written, and the exit code is 1 when
the files on disk are out of date, which is what a CI job wants.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `app` | [IHost](https://learn.microsoft.com/dotnet/api/microsoft.extensions.hosting.ihost) |  |
| `args` | [string\[\]](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionsExtensions.cs#L63)
