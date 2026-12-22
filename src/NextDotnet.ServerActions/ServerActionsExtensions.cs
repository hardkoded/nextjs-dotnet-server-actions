using Microsoft.Extensions.Options;

namespace NextDotnet.ServerActions;

/// <summary>Registers and maps the server actions.</summary>
public static class ServerActionsExtensions
{
    /// <summary>The command line argument that generates the TypeScript files and exits.</summary>
    public const string GenerateCommand = "generate-server-actions";

    /// <summary>Adds the services of the server actions.</summary>
    public static IServiceCollection AddServerActions(this IServiceCollection services, Action<ServerActionsOptions>? configure = null)
    {
        if (configure is not null)
        {
            services.Configure(configure);
        }

        // Lets action classes take the context in their constructor.
        services.AddScoped<ServerActionContextHolder>();
        services.AddScoped(provider => provider.GetRequiredService<ServerActionContextHolder>().Context
            ?? throw new InvalidOperationException("ServerActionContext is only available while a server action runs."));
        services.AddSingleton<ServerActionRegistry>();
        services.AddSingleton<ServerActionEndpoint>();
        return services;
    }

    /// <summary>
    /// Maps the endpoint the Next.js server posts actions to. In the Development environment it
    /// also writes the TypeScript files to <see cref="ServerActionsOptions.TypeScriptOutputDirectory"/>.
    /// </summary>
    public static IEndpointConventionBuilder MapServerActions(this IEndpointRouteBuilder endpoints)
    {
        var services = endpoints.ServiceProvider;
        var options = services.GetRequiredService<IOptions<ServerActionsOptions>>().Value;
        var environment = services.GetRequiredService<IHostEnvironment>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("NextDotnet.ServerActions");

        // Resolved now so that a wrong action stops the app at startup, not at the first call.
        var registry = services.GetRequiredService<ServerActionRegistry>();
        logger.LogInformation("Mapped {Count} server actions at {Prefix}.", registry.Actions.Count, options.RoutePrefix);

        if (environment.IsDevelopment() && options.TypeScriptOutputDirectory is not null)
        {
            var directory = Path.GetFullPath(options.TypeScriptOutputDirectory, environment.ContentRootPath);
            var changed = new TypeScriptGenerator(options, registry.Actions).WriteTo(directory);
            logger.LogInformation("Generated the TypeScript of the server actions in {Directory} ({Count} files changed).", directory, changed.Count);
        }

        var endpoint = services.GetRequiredService<ServerActionEndpoint>();
        return endpoints
            .MapPost(options.RoutePrefix.TrimEnd('/') + "/{**id}", (HttpContext http, string id) => endpoint.HandleAsync(http, id))
            .ExcludeFromDescription()
            .DisableAntiforgery();
    }

    /// <summary>
    /// Generates the TypeScript files when the app was started with
    /// <c>generate-server-actions [directory] [--check]</c>, and returns true: the app should then
    /// exit instead of running. With <c>--check</c> nothing is written, and the exit code is 1 when
    /// the files on disk are out of date, which is what a CI job wants.
    /// </summary>
    public static bool TryGenerateServerActions(this IHost app, string[] args)
    {
        if (args.Length == 0 || args[0] != GenerateCommand)
        {
            return false;
        }

        var options = app.Services.GetRequiredService<IOptions<ServerActionsOptions>>().Value;
        var environment = app.Services.GetRequiredService<IHostEnvironment>();
        var check = args.Contains("--check");
        var target = args.Skip(1).FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal)) ?? options.TypeScriptOutputDirectory;
        if (target is null)
        {
            Console.Error.WriteLine($"Pass a directory, or set {nameof(ServerActionsOptions)}.{nameof(ServerActionsOptions.TypeScriptOutputDirectory)}.");
            Environment.ExitCode = 2;
            return true;
        }

        var directory = Path.GetFullPath(target, environment.ContentRootPath);
        var generator = new TypeScriptGenerator(options, app.Services.GetRequiredService<ServerActionRegistry>().Actions);
        if (check)
        {
            var stale = generator.Generate()
                .Where(f => !File.Exists(Path.Combine(directory, f.Key)) || File.ReadAllText(Path.Combine(directory, f.Key)) != f.Value)
                .Select(f => f.Key)
                .ToList();
            if (stale.Count > 0)
            {
                Console.Error.WriteLine($"Out of date in {directory}: {string.Join(", ", stale)}. Run 'dotnet run -- {GenerateCommand}'.");
                Environment.ExitCode = 1;
            }
            else
            {
                Console.WriteLine($"The server actions in {directory} are up to date.");
            }

            return true;
        }

        var changed = generator.WriteTo(directory);
        Console.WriteLine($"Generated the server actions in {directory} ({changed.Count} files changed).");
        return true;
    }
}
