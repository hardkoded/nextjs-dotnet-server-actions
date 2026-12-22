namespace NextDotnet.ServerActions;

/// <summary>
/// Marks a public method as a server action. A typed <c>'use server'</c> TypeScript function is
/// generated for it, so it can be used from React exactly like a Next.js Server Action.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ServerActionAttribute : Attribute
{
    /// <summary>
    /// Overrides the generated TypeScript function name. Defaults to the method name in camelCase
    /// (without an <c>Async</c> suffix).
    /// </summary>
    public string? Name { get; set; }
}

/// <summary>
/// Overrides the group of the actions declared in a class. The group is the name of the generated
/// TypeScript file and the first segment of the action id. Defaults to the class name in kebab-case
/// without an <c>Actions</c> suffix (<c>TodoActions</c> becomes <c>todo</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ServerActionGroupAttribute(string name) : Attribute
{
    /// <summary>The group name.</summary>
    public string Name { get; } = name;
}

/// <summary>
/// Marks the parameter that receives the <c>FormData</c> of a form submission. The fields are bound
/// to the parameter type by name, with the usual conversions for numbers, booleans and checkboxes.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class FormDataAttribute : Attribute;
