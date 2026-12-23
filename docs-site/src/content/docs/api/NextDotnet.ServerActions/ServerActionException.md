---
title: "ServerActionException"
description: "An expected failure of a server action. Its code and message are sent to the caller, unlike those of any other exception, which are replaced with a generic e..."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionException"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionException"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public class ServerActionException : Exception, ISerializable
```


An expected failure of a server action. Its code and message are sent to the caller, unlike
those of any other exception, which are replaced with a generic error.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object) → [Exception](https://learn.microsoft.com/dotnet/api/system.exception)

**Implements:** [ISerializable](https://learn.microsoft.com/dotnet/api/system.runtime.serialization.iserializable)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L28)

## Constructors

<a id="NextDotnet_ServerActions_ServerActionException__ctor_"></a>
<a id="NextDotnet_ServerActions_ServerActionException__ctor_System_String_System_String_System_Int32_System_Collections_Generic_IReadOnlyDictionary_System_String_System_String____"></a>

### `ServerActionException(string, string, int, IReadOnlyDictionary<string, string[]>?)`


```csharp
public ServerActionException(string message, string code = "ERROR", int statusCode = 400, IReadOnlyDictionary<string, string[]>? fieldErrors = null)
```


Creates the exception.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `message` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `code` | [string](https://learn.microsoft.com/dotnet/api/system.string) |  |
| `statusCode` | [int](https://learn.microsoft.com/dotnet/api/system.int32) |  |
| `fieldErrors` | [IReadOnlyDictionary&lt;string, string\[\]&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2) |  |

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L31)

## Properties

<a id="NextDotnet_ServerActions_ServerActionException_Code_"></a>
<a id="NextDotnet_ServerActions_ServerActionException_Code"></a>

### Code


```csharp
public string Code { get; }
```


A stable error code.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L44)

<a id="NextDotnet_ServerActions_ServerActionException_FieldErrors_"></a>
<a id="NextDotnet_ServerActions_ServerActionException_FieldErrors"></a>

### FieldErrors


```csharp
public IReadOnlyDictionary<string, string[]>? FieldErrors { get; }
```


Validation messages by field name.

**Value:** [IReadOnlyDictionary&lt;string, string\[\]&gt;](https://learn.microsoft.com/dotnet/api/system.collections.generic.ireadonlydictionary-2)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L50)

<a id="NextDotnet_ServerActions_ServerActionException_StatusCode_"></a>
<a id="NextDotnet_ServerActions_ServerActionException_StatusCode"></a>

### StatusCode


```csharp
public int StatusCode { get; }
```


The HTTP status of the response to the Next.js server.

**Value:** [int](https://learn.microsoft.com/dotnet/api/system.int32)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L47)
