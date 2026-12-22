using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using NextDotnet.ServerActions;

namespace Demo.Api.Actions;

public sealed class SignInForm
{
    [Required(ErrorMessage = "Enter your name.")]
    [StringLength(30, MinimumLength = 2, ErrorMessage = "Use between 2 and 30 characters.")]
    public string? Name { get; set; }
}

public static class SessionActions
{
    /// <summary>The name of the signed-in user, or null.</summary>
    [ServerAction]
    public static string? GetCurrentUser(ServerActionContext context) => context.User.Identity?.Name;

    /// <summary>
    /// A form action for useActionState: it takes the previous state and the FormData, and
    /// returns the next state. A validation failure never reaches this code: it comes back as a
    /// failed state with FieldErrors.
    /// </summary>
    [ServerAction]
    public static async Task<ActionState<string>> SignIn(
        ActionState<string>? previous, [FormData] SignInForm form, ServerActionContext context)
    {
        var name = form.Name!.Trim();
        if (name.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            return ActionState.Failure<string>("That name is taken.", fieldErrors: new Dictionary<string, string[]>
            {
                ["name"] = ["Pick another name."],
            });
        }

        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, name)], CookieAuthenticationDefaults.AuthenticationScheme);
        await context.HttpContext.SignInAsync(new ClaimsPrincipal(identity));

        // Like redirect() of Next.js, it stops the action here.
        context.Redirect("/");
        return ActionState.Success(name);
    }

    [ServerAction]
    public static async Task SignOut(ServerActionContext context)
    {
        await context.HttpContext.SignOutAsync();
        context.Redirect("/login");
    }
}
