---
title: "NextDotnet.ServerActions"
description: "Attributes, options, the action context, action states, errors, and the form types."
editUrl: false
sidebar:
  label: "NextDotnet.ServerActions"
---

[API reference](/api/)

Attributes, options, the action context, action states, errors, and the form types.

## Classes

| Type | Summary |
| --- | --- |
| [ActionFile](/api/NextDotnet.ServerActions/ActionFile/) | A file sent in the FormData of a form submission. |
| [ActionFormData](/api/NextDotnet.ServerActions/ActionFormData/) | The raw FormData of a form submission. Use it as a parameter type when binding to a class is not enough. |
| [ActionState](/api/NextDotnet.ServerActions/ActionState/) | Factory methods for ActionState%601. |
| [ActionState&lt;T&gt;](/api/NextDotnet.ServerActions/ActionState-1/) | The result of an action that reports expected failures as data instead of throwing. It is the natural state type for React's useActionState. When an action returns ActionState%601, validation errors, authorization failures and ServerActionException are converted into a failed state automatically. |
| [FormDataAttribute](/api/NextDotnet.ServerActions/FormDataAttribute/) | Marks the parameter that receives the FormData of a form submission. The fields are bound to the parameter type by name, with the usual conversions for numbers, booleans and checkboxes. |
| [ServerActionAttribute](/api/NextDotnet.ServerActions/ServerActionAttribute/) | Marks a public method as a server action. A typed 'use server' TypeScript function is generated for it, so it can be used from React exactly like a Next.js Server Action. |
| [ServerActionContext](/api/NextDotnet.ServerActions/ServerActionContext/) | The Next.js side of a running action. Add it as a parameter of an action method to revalidate caches, refresh the page or redirect. The calls are recorded and applied by the Next.js server once the action returns. |
| [ServerActionErrorCodes](/api/NextDotnet.ServerActions/ServerActionErrorCodes/) | Well-known error codes. |
| [ServerActionException](/api/NextDotnet.ServerActions/ServerActionException/) | An expected failure of a server action. Its code and message are sent to the caller, unlike those of any other exception, which are replaced with a generic error. |
| [ServerActionGroupAttribute](/api/NextDotnet.ServerActions/ServerActionGroupAttribute/) | Overrides the group of the actions declared in a class. The group is the name of the generated TypeScript file and the first segment of the action id. Defaults to the class name in kebab-case without an Actions suffix (TodoActions becomes todo). |
| [ServerActionsExtensions](/api/NextDotnet.ServerActions/ServerActionsExtensions/) | Registers and maps the server actions. |
| [ServerActionsOptions](/api/NextDotnet.ServerActions/ServerActionsOptions/) | Options of the server actions. |

## Enums

| Type | Summary |
| --- | --- |
| [RedirectKind](/api/NextDotnet.ServerActions/RedirectKind/) | How a redirect changes the browser history. |
| [RevalidateKind](/api/NextDotnet.ServerActions/RevalidateKind/) | What a path passed to RevalidateKind%7d) refers to. |
