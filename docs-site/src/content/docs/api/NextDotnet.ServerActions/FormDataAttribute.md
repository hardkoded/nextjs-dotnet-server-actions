---
title: "FormDataAttribute"
description: "Marks the parameter that receives the FormData of a form submission. The fields are bound to the parameter type by name, with the usual conversions for numbe..."
editUrl: false
prev: false
next: false
sidebar:
  label: "FormDataAttribute"
  hidden: true
---

<a id="NextDotnet_ServerActions_FormDataAttribute"></a>

Namespace: [NextDotnet.ServerActions](/api/NextDotnet.ServerActions/)


```csharp
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class FormDataAttribute : Attribute
```


Marks the parameter that receives the `FormData` of a form submission. The fields are bound
to the parameter type by name, with the usual conversions for numbers, booleans and checkboxes.

**Inheritance:** [object](https://learn.microsoft.com/dotnet/api/system.object) → [Attribute](https://learn.microsoft.com/dotnet/api/system.attribute)

[View source](https://github.com/hardkoded/nextjs-dotnet-server-actions/blob/main/src/NextDotnet.ServerActions/Attributes.cs#L33)
