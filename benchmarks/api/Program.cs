using Benchmarks.Api;
using NextDotnet.ServerActions;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// The default request logging would be a cost that Node and Go do not pay.
builder.Logging.SetMinimumLevel(LogLevel.Warning);

builder.Services.AddSingleton(_ =>
{
    // The same pool size as pg and pgx, with prepared statements.
    var connection = new NpgsqlConnectionStringBuilder(builder.Configuration["BENCH_NPGSQL"])
    {
        MaxPoolSize = 16,
        MaxAutoPrepare = 2,
        AutoPrepareMinUsages = 2,
    };
    return NpgsqlDataSource.Create(connection);
});
builder.Services.AddSingleton<Work>();
builder.Services.AddServerActions(options =>
{
    options.TypeScriptOutputDirectory = "../web/src/actions-dotnet";
    options.SharedSecret = builder.Configuration["DOTNET_ACTIONS_SECRET"];
});

var app = builder.Build();

if (app.TryGenerateServerActions(args))
{
    return;
}

app.MapServerActions();

// ".NET direct": the same work behind minimal APIs, without Next.js in front.
app.MapGet("/direct/ping", (Work work) => work.Ping());
app.MapGet("/direct/database", async (string mode, int id, Work work, CancellationToken cancellationToken) =>
    mode == "lookup"
        ? Results.Json(await work.LookupAsync(id, cancellationToken))
        : Results.Json(await work.MixedAsync(id, cancellationToken)));
app.MapGet("/direct/primes", (Work work) => work.Primes());
app.MapGet("/direct/workflow", (string mode, Work work, CancellationToken cancellationToken) =>
    work.WorkflowAsync(mode, cancellationToken));

app.Run();
