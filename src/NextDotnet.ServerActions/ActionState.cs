namespace NextDotnet.ServerActions;

/// <summary>
/// The result of an action that reports expected failures as data instead of throwing. It is the
/// natural state type for React's <c>useActionState</c>.
/// When an action returns <see cref="ActionState{T}"/>, validation errors, authorization failures
/// and <see cref="ServerActionException"/> are converted into a failed state automatically.
/// </summary>
/// <typeparam name="T">The type of the data returned on success.</typeparam>
public sealed record ActionState<T>
{
    /// <summary>Whether the action succeeded.</summary>
    public bool Ok { get; init; }

    /// <summary>The data returned on success.</summary>
    public T? Data { get; init; }

    /// <summary>A message for the user.</summary>
    public string? Message { get; init; }

    /// <summary>A stable error code, set on failure.</summary>
    public string? Code { get; init; }

    /// <summary>Validation messages by field name (camelCase), set on failure.</summary>
    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; init; }
}

/// <summary>Factory methods for <see cref="ActionState{T}"/>.</summary>
public static class ActionState
{
    /// <summary>Creates a successful state.</summary>
    public static ActionState<T> Success<T>(T data, string? message = null) =>
        new() { Ok = true, Data = data, Message = message };

    /// <summary>Creates a failed state.</summary>
    public static ActionState<T> Failure<T>(
        string message,
        string code = ServerActionErrorCodes.Error,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null) =>
        new() { Ok = false, Message = message, Code = code, FieldErrors = fieldErrors };
}
