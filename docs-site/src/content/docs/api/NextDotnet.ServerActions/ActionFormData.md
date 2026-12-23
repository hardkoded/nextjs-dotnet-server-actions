---
title: "ActionFormData"
description: "The raw FormData of a form submission. Use it as a parameter type when binding to a class is not enough."
editUrl: false
prev: false
next: false
sidebar:
  label: "ActionFormData"
  hidden: true
---

<a id="NextDotnet_ServerActions_ActionFormData"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public sealed class ActionFormData
```


The raw `FormData` of a form submission. Use it as a parameter type when binding to a
class is not enough.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L35)

## Properties

<a id="NextDotnet_ServerActions_ActionFormData_Keys_"></a>
<a id="NextDotnet_ServerActions_ActionFormData_Keys"></a>

### Keys


```csharp
public IEnumerable<string> Keys { get; }
```


The names of the text fields.

**Value:** [IEnumerable&lt;string&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ienumerable-1)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L47)

## Methods

<a id="NextDotnet_ServerActions_ActionFormData_Get_"></a>
<a id="NextDotnet_ServerActions_ActionFormData_Get_System_String_"></a>

### Get(string)


```csharp
public string? Get(string name)
```


The first value of a text field, or null.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `name` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L50)

<a id="NextDotnet_ServerActions_ActionFormData_GetAll_"></a>
<a id="NextDotnet_ServerActions_ActionFormData_GetAll_System_String_"></a>

### GetAll(string)


```csharp
public IReadOnlyList<string> GetAll(string name)
```


All the values of a text field.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `name` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** [IReadOnlyList&lt;string&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L53)

<a id="NextDotnet_ServerActions_ActionFormData_GetFile_"></a>
<a id="NextDotnet_ServerActions_ActionFormData_GetFile_System_String_"></a>

### GetFile(string)


```csharp
public ActionFile? GetFile(string name)
```


The first file of a file field, or null.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `name` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** [ActionFile](/api/NextDotnet.ServerActions/ActionFile/)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L56)

<a id="NextDotnet_ServerActions_ActionFormData_GetFiles_"></a>
<a id="NextDotnet_ServerActions_ActionFormData_GetFiles_System_String_"></a>

### GetFiles(string)


```csharp
public IReadOnlyList<ActionFile> GetFiles(string name)
```


All the files of a file field.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `name` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** [IReadOnlyList&lt;ActionFile&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlylist-1)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L59)
