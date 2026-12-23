using NextDotnet.ServerActions;

namespace Benchmarks.Api.Actions;

[ServerActionGroup("bench")]
public sealed class BenchActions(Work work)
{
    [ServerAction]
    public Ping Ping() => work.Ping();

    [ServerAction]
    public Task<Product> Lookup(int id, CancellationToken cancellationToken) => work.LookupAsync(id, cancellationToken);

    [ServerAction]
    public Task<Mixed> Mixed(int id, CancellationToken cancellationToken) => work.MixedAsync(id, cancellationToken);

    [ServerAction]
    public Primes Primes() => work.Primes();

    [ServerAction]
    public Task<Workflow> Workflow(string mode, CancellationToken cancellationToken) =>
        work.WorkflowAsync(mode, cancellationToken);
}
