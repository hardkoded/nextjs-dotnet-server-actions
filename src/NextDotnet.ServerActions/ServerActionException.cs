namespace NextDotnet.ServerActions;

/// <summary>Well-known error codes.</summary>
public static class ServerActionErrorCodes
{
    /// <summary>A generic, expected failure.</summary>
    public const string Error = "ERROR";
    /// <summary>The input failed validation.</summary>
    public const string ValidationFailed = "VALIDATION_FAILED";
    /// <summary>The arguments could not be read.</summary>
    public const string InvalidArguments = "INVALID_ARGUMENTS";
    /// <summary>The caller is not authenticated.</summary>
    public const string Unauthorized = "UNAUTHORIZED";
    /// <summary>The caller is not allowed to run the action.</summary>
    public const string Forbidden = "FORBIDDEN";
    /// <summary>No action has the requested id.</summary>
    public const string ActionNotFound = "ACTION_NOT_FOUND";
    /// <summary>The caller did not present the shared secret.</summary>
    public const string InvalidSecret = "INVALID_SECRET";
    /// <summary>An unexpected error.</summary>
    public const string InternalError = "INTERNAL_ERROR";
}

/// <summary>
/// An expected failure of a server action. Its code and message are sent to the caller, unlike
/// those of any other exception, which are replaced with a generic error.
/// </summary>
public class ServerActionException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ServerActionException(
        string message,
        string code = ServerActionErrorCodes.Error,
        int statusCode = StatusCodes.Status400BadRequest,
        IReadOnlyDictionary<string, string[]>? fieldErrors = null)
        : base(message)
    {
        Code = code;
        StatusCode = statusCode;
        FieldErrors = fieldErrors;
    }

    /// <summary>A stable error code.</summary>
    public string Code { get; }

    /// <summary>The HTTP status of the response to the Next.js server.</summary>
    public int StatusCode { get; }

    /// <summary>Validation messages by field name.</summary>
    public IReadOnlyDictionary<string, string[]>? FieldErrors { get; }
}

/// <summary>Thrown by <see cref="ServerActionContext.Redirect"/> to stop the action.</summary>
internal sealed class ServerActionRedirectException() : Exception("The server action redirected.");
