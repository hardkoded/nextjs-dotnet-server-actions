using Demo.Api;
using Microsoft.AspNetCore.Authentication.Cookies;
using NextDotnet.ServerActions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<TodoStore>();

// Plain ASP.NET Core cookie authentication. The Next.js server sends the cookies of the browser
// with every action, and sets in the browser the cookies an action sets, so it just works.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => options.Cookie.Name = "demo_session");
builder.Services.AddAuthorization();

builder.Services.AddServerActions(options =>
{
    // Written when the app starts in Development, so `dotnet watch` keeps the Next.js app in sync.
    options.TypeScriptOutputDirectory = "../web/src/actions";

    // Required outside Development. The Next.js server sends its DOTNET_ACTIONS_SECRET, so reading
    // the same variable here lets one environment variable configure both sides of a deployment.
    options.SharedSecret = builder.Configuration["ServerActions:SharedSecret"] ?? builder.Configuration["DOTNET_ACTIONS_SECRET"];
});

var app = builder.Build();

// `dotnet run -- generate-server-actions [--check]` writes (or checks) the TypeScript and exits.
if (app.TryGenerateServerActions(args))
{
    return;
}

app.UseAuthentication();
app.UseAuthorization();

app.MapServerActions();
app.MapGet("/", () => "The demo backend is running. Open the Next.js app at http://localhost:3000.");

app.Run();
