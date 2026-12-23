---
title: "ServerActionGroupAttribute"
description: "Overrides the group of the actions declared in a class. The group is the name of the generated TypeScript file and the first segment of the action id. Defaul..."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionGroupAttribute"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionGroupAttribute"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
[AttributeUsage(AttributeTargets.Class)]
public sealed class ServerActionGroupAttribute : Attribute
```


Overrides the group of the actions declared in a class. The group is the name of the generated
TypeScript file and the first segment of the action id. Defaults to the class name in kebab-case
without an `Actions` suffix (`TodoActions` becomes `todo`).

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object) → [Attribute](https://learn.microsoft.com/dotnet/api/system.attribute)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L22)

## Constructors

<a id="NextDotnet_ServerActions_ServerActionGroupAttribute__ctor_"></a>
<a id="NextDotnet_ServerActions_ServerActionGroupAttribute__ctor_System_String_"></a>

### ServerActionGroupAttribute(string)


```csharp
public ServerActionGroupAttribute(string name)
```


Overrides the group of the actions declared in a class. The group is the name of the generated
TypeScript file and the first segment of the action id. Defaults to the class name in kebab-case
without an `Actions` suffix (`TodoActions` becomes `todo`).

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `name` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L22)

## Properties

<a id="NextDotnet_ServerActions_ServerActionGroupAttribute_Name_"></a>
<a id="NextDotnet_ServerActions_ServerActionGroupAttribute_Name"></a>

### Name


```csharp
public string Name { get; }
```


The group name.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L26)
