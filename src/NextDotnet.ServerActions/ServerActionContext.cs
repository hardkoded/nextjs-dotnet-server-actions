using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;

namespace NextDotnet.ServerActions;

/// <summary>How a redirect changes the browser history.</summary>
public enum RedirectKind
{
    /// <summary>Adds a history entry.</summary>
    Push,
    /// <summary>Replaces the current history entry.</summary>
    Replace,
}

/// <summary>What a path passed to <see cref="ServerActionContext.RevalidatePath"/> refers to.</summary>
public enum RevalidateKind
{
    /// <summary>A page.</summary>
    Page,
    /// <summary>A layout, and everything under it.</summary>
    Layout,
}

/// <summary>
/// The Next.js side of a running action. Add it as a parameter of an action method to revalidate
/// caches, refresh the page or redirect. The calls are recorded and applied by the Next.js server
/// once the action returns.
/// </summary>
public sealed class ServerActionContext
{
    private readonly List<ServerActionEffect> _effects = [];

    internal ServerActionContext(HttpContext httpContext) => HttpContext = httpContext;

    /// <summary>
    /// The request sent by the Next.js server. It carries the cookies and the <c>Authorization</c>
    /// header of the browser request, and cookies appended to its response are set in the browser.
    /// </summary>
    public HttpContext HttpContext { get; }

    /// <summary>The user of the request.</summary>
    public ClaimsPrincipal User => HttpContext.User;

    internal IReadOnlyList<ServerActionEffect> Effects => _effects;

    /// <summary>Same as <c>revalidatePath</c> from <c>next/cache</c>.</summary>
    public void RevalidatePath(string path, RevalidateKind? kind = null) =>
        _effects.Add(new("revalidatePath") { Path = path, Kind = kind?.ToString().ToLowerInvariant() });

    /// <summary>Same as <c>revalidateTag</c> from <c>next/cache</c>: stale-while-revalidate.</summary>
    public void RevalidateTag(string tag, string profile = "max") =>
        _effects.Add(new("revalidateTag") { Tag = tag, Profile = profile });

    /// <summary>Same as <c>updateTag</c> from <c>next/cache</c>: expires the tag immediately.</summary>
    public void UpdateTag(string tag) => _effects.Add(new("updateTag") { Tag = tag });

    /// <summary>Same as <c>refresh</c> from <c>next/cache</c>: re-renders the current route.</summary>
    public void Refresh() => _effects.Add(new("refresh"));

    /// <summary>
    /// Same as <c>redirect</c> from <c>next/navigation</c>. Like in Next.js, it stops the action:
    /// code after the call does not run. Revalidate before redirecting.
    /// </summary>
    [DoesNotReturn]
    public void Redirect(string url, RedirectKind kind = RedirectKind.Push)
    {
        _effects.Add(new("redirect") { Url = url, Kind = kind.ToString().ToLowerInvariant() });
        throw new ServerActionRedirectException();
    }
}

internal sealed class ServerActionContextHolder
{
    public ServerActionContext? Context { get; set; }
}

internal sealed record ServerActionEffect(string Type)
{
    public string? Path { get; init; }
    public string? Tag { get; init; }
    public string? Profile { get; init; }
    public string? Url { get; init; }
    public string? Kind { get; init; }
}
