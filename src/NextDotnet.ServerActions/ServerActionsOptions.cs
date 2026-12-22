using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NextDotnet.ServerActions;

/// <summary>Options of the server actions.</summary>
public sealed class ServerActionsOptions
{
    /// <summary>
    /// The assemblies scanned for <see cref="ServerActionAttribute"/>. When empty, the entry
    /// assembly is scanned.
    /// </summary>
    public IList<Assembly> Assemblies { get; } = [];

    /// <summary>The path the Next.js server posts actions to.</summary>
    public string RoutePrefix { get; set; } = "/_server-actions";

    /// <summary>
    /// A secret shared with the Next.js server (its <c>DOTNET_ACTIONS_SECRET</c> variable). The
    /// endpoint is meant to be called by the Next.js server only, never by browsers: outside the
    /// Development environment calls are refused unless a secret is set, or
    /// <see cref="AllowCallsWithoutSecret"/> is true.
    /// </summary>
    public string? SharedSecret { get; set; }

    /// <summary>
    /// Accepts calls without a secret outside Development. Only for backends that nothing but the
    /// Next.js server can reach.
    /// </summary>
    public bool AllowCallsWithoutSecret { get; set; }

    /// <summary>
    /// The directory the TypeScript functions are written to when the app starts in the
    /// Development environment, relative to the content root. Usually a folder of the Next.js app
    /// such as <c>../web/src/actions</c>. Null turns it off.
    /// </summary>
    public string? TypeScriptOutputDirectory { get; set; }

    /// <summary>The module the generated code imports its runtime from.</summary>
    public string RuntimeModule { get; set; } = "@hardkoded/nextjs-dotnet-server-actions";

    /// <summary>The largest request body accepted, in bytes. Null keeps the server's limit.</summary>
    public long? MaxRequestBodySize { get; set; }

    /// <summary>
    /// How arguments and results are serialized. The generated TypeScript types follow its naming
    /// policy, and expect enums as strings.
    /// </summary>
    public JsonSerializerOptions JsonSerializerOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Scans the assembly of a type for actions.</summary>
    public ServerActionsOptions AddActionsFromAssemblyOf<T>()
    {
        var assembly = typeof(T).Assembly;
        if (!Assemblies.Contains(assembly))
        {
            Assemblies.Add(assembly);
        }

        return this;
    }
}
