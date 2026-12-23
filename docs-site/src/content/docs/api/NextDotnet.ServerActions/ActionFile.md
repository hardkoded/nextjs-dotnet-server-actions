---
title: "ActionFile"
description: "A file sent in the FormData of a form submission."
editUrl: false
prev: false
next: false
sidebar:
  label: "ActionFile"
  hidden: true
---

<a id="NextDotnet_ServerActions_ActionFile"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
[JsonConverter(typeof(ActionFileJsonConverter))]
public sealed class ActionFile
```


A file sent in the `FormData` of a form submission.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L7)

## Properties

<a id="NextDotnet_ServerActions_ActionFile_ContentType_"></a>
<a id="NextDotnet_ServerActions_ActionFile_ContentType"></a>

### ContentType


```csharp
public string ContentType { get; }
```


The content type given by the browser.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L18)

<a id="NextDotnet_ServerActions_ActionFile_FileName_"></a>
<a id="NextDotnet_ServerActions_ActionFile_FileName"></a>

### FileName


```csharp
public string FileName { get; }
```


The file name given by the browser. Do not trust it as a path.

**Value:** [string](https://learn.microsoft.com/dotnet/api/system.string)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L15)

<a id="NextDotnet_ServerActions_ActionFile_Length_"></a>
<a id="NextDotnet_ServerActions_ActionFile_Length"></a>

### Length


```csharp
public long Length { get; }
```


The size in bytes.

**Value:** [long](https://learn.microsoft.com/dotnet/api/system.int64)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L21)

## Methods

<a id="NextDotnet_ServerActions_ActionFile_CopyToAsync_"></a>
<a id="NextDotnet_ServerActions_ActionFile_CopyToAsync_System_IO_Stream_System_Threading_CancellationToken_"></a>

### CopyToAsync(Stream, CancellationToken)


```csharp
public Task CopyToAsync(Stream target, CancellationToken cancellationToken = default)
```


Copies the content to a stream.

**Parameters**

| Name | Type | Description |
| --- | --- | --- |
| `target` | [Stream](https://learn.microsoft.com/dotnet/api/system.io.stream) |  |
| `cancellationToken` | [CancellationToken](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken) |  |

**Returns:** [Task](https://learn.microsoft.com/dotnet/api/system.threading.tasks.task)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L27)

<a id="NextDotnet_ServerActions_ActionFile_OpenReadStream_"></a>
<a id="NextDotnet_ServerActions_ActionFile_OpenReadStream"></a>

### OpenReadStream()


```csharp
public Stream OpenReadStream()
```


Opens the content for reading.

**Returns:** [Stream](https://learn.microsoft.com/dotnet/api/system.io.stream)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/ActionFormData.cs#L24)
