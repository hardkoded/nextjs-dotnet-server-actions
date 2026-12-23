---
title: "ServerActionErrorCodes"
description: "Well-known error codes."
editUrl: false
prev: false
next: false
sidebar:
  label: "ServerActionErrorCodes"
  hidden: true
---

<a id="NextDotnet_ServerActions_ServerActionErrorCodes"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
public static class ServerActionErrorCodes
```


Well-known error codes.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L4)

## Fields

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_ActionNotFound"></a>

### ActionNotFound


```csharp
public const string ActionNotFound = "ACTION_NOT_FOUND"
```


No action has the requested id.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L17)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_Error"></a>

### Error


```csharp
public const string Error = "ERROR"
```


A generic, expected failure.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L7)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_Forbidden"></a>

### Forbidden


```csharp
public const string Forbidden = "FORBIDDEN"
```


The caller is not allowed to run the action.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L15)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_InternalError"></a>

### InternalError


```csharp
public const string InternalError = "INTERNAL_ERROR"
```


An unexpected error.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L21)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_InvalidArguments"></a>

### InvalidArguments


```csharp
public const string InvalidArguments = "INVALID_ARGUMENTS"
```


The arguments could not be read.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L11)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_InvalidSecret"></a>

### InvalidSecret


```csharp
public const string InvalidSecret = "INVALID_SECRET"
```


The caller did not present the shared secret.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L19)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_Unauthorized"></a>

### Unauthorized


```csharp
public const string Unauthorized = "UNAUTHORIZED"
```


The caller is not authenticated.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L13)

<a id="NextDotnet_ServerActions_ServerActionErrorCodes_ValidationFailed"></a>

### ValidationFailed


```csharp
public const string ValidationFailed = "VALIDATION_FAILED"
```


The input failed validation.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ServerActionException.cs#L9)
