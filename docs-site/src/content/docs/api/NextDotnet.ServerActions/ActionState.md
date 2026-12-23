---
title: "ActionState"
description: "Factory methods for ActionState%601."
editUrl: false
prev: false
next: false
sidebar:
  label: "ActionState"
  hidden: true
---

<a id="NextDotnet_ServerActions_ActionState"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public static class ActionState
```


Factory methods for `ActionState%601`.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L29)

## Methods

<a id="NextDotnet_ServerActions_ActionState_Failure_"></a>
<a id="NextDotnet_ServerActions_ActionState_Failure__1_System_String_System_String_System_Collections_Generic_IReadOnlyDictionary_System_String_System_String____"></a>

### `Failure<T>(string, string, IReadOnlyDictionary<string, string[]>?)`


```csharp
public static ActionState<T> Failure<T>(string message, string code = "ERROR", IReadOnlyDictionary<string, string[]>? fieldErrors = null)
```


Creates a failed state.

**Type parameters**

| Name | Description |
| --- | --- |
| `T` |  |

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `message` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `code` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `fieldErrors` | [IReadOnlyDictionary&lt;string, string\[\]&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2) |  |

**Returns:** `ActionState&lt;T&gt;`

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L36)

<a id="NextDotnet_ServerActions_ActionState_Success_"></a>
<a id="NextDotnet_ServerActions_ActionState_Success__1___0_System_String_"></a>

### `Success<T>(T, string?)`


```csharp
public static ActionState<T> Success<T>(T data, string? message = null)
```


Creates a successful state.

**Type parameters**

| Name | Description |
| --- | --- |
| `T` |  |

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `data` | `T` |  |
| `message` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |

**Returns:** `ActionState&lt;T&gt;`

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionState.cs#L32)
