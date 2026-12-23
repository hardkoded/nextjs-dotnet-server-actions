---
title: "ActionState<T>"
description: "The result of an action that reports expected failures as data instead of throwing. It is the natural state type for React's useActionState. When an action r..."
editUrl: false
prev: false
next: false
sidebar:
  label: "ActionState<T>"
  hidden: true
---

<a id="NextDotnet_ServerActions_ActionState_1"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public sealed record ActionState<T> : IEquatable<ActionState<T>>
```


The result of an action that reports expected failures as data instead of throwing. It is the
natural state type for React's `useActionState`.
When an action returns `ActionState%601`, validation errors, authorization failures
and [ServerActionException](/api/NextDotnet.ServerActions/ServerActionException/) are converted into a failed state automatically.

**Type parameters**

| Name | Description |
| --- | --- |
| `T` | The type of the data returned on success. |

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

**Implements:** [IEquatable&lt;ActionState&lt;T&gt;&gt;](https://learn.microsoft.com/dotnet/api/system.iequatable-1)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L10)

## Properties

<a id="NextDotnet_ServerActions_ActionState_1_Code_"></a>
<a id="NextDotnet_ServerActions_ActionState_1_Code"></a>

### Code


```csharp
public string? Code { get; init; }
```


A stable error code, set on failure.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L22)

<a id="NextDotnet_ServerActions_ActionState_1_Data_"></a>
<a id="NextDotnet_ServerActions_ActionState_1_Data"></a>

### Data


```csharp
public T? Data { get; init; }
```


The data returned on success.

**Value:** `T`

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L16)

<a id="NextDotnet_ServerActions_ActionState_1_FieldErrors_"></a>
<a id="NextDotnet_ServerActions_ActionState_1_FieldErrors"></a>

### FieldErrors


```csharp
public IReadOnlyDictionary<string, string[]>? FieldErrors { get; init; }
```


Validation messages by field name (camelCase), set on failure.

**Value:** [IReadOnlyDictionary&lt;string, string\[\]&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L25)

<a id="NextDotnet_ServerActions_ActionState_1_Message_"></a>
<a id="NextDotnet_ServerActions_ActionState_1_Message"></a>

### Message


```csharp
public string? Message { get; init; }
```


A message for the user.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L19)

<a id="NextDotnet_ServerActions_ActionState_1_Ok_"></a>
<a id="NextDotnet_ServerActions_ActionState_1_Ok"></a>

### Ok


```csharp
public bool Ok { get; init; }
```


Whether the action succeeded.

**Value:** [bool](https://learn.microsoft.com/dotnet/api/system.boolean)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L13)
