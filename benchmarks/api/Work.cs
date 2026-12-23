using Npgsql;

namespace Benchmarks.Api;

public sealed record Ping(string Message);

public sealed record Product(int Id, int Price, string Name);

public sealed record Item(int Id, string Name, int Total);

public sealed record Mixed(IReadOnlyList<Item> Items);

public sealed record Primes(int Count);

public sealed record Workflow(IReadOnlyList<int> Values);

/// <summary>The work of the .NET implementations: the same SQL, checks and transforms as Node and Go.</summary>
public sealed class Work(NpgsqlDataSource database)
{
    private const string LookupSql = "SELECT id, price, name FROM bench_products WHERE id = $1";
    private const string MixedSql = "SELECT id, price, name FROM bench_products WHERE id >= $1 ORDER BY id LIMIT 64";

    public Ping Ping() => new("pong");

    public async Task<Product> LookupAsync(int id, CancellationToken cancellationToken)
    {
        await using var command = Command(LookupSql, id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Missing product.");
        }

        return new(reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2));
    }

    public async Task<Mixed> MixedAsync(int id, CancellationToken cancellationToken)
    {
        await using var command = Command(MixedSql, id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var items = new List<Item>(64);
        while (await reader.ReadAsync(cancellationToken))
        {
            var (rowId, price, name) = (reader.GetInt32(0), reader.GetInt32(1), reader.GetString(2));
            if (rowId != id + items.Count || price != rowId % 1000 || name != $"item-{rowId}")
            {
                throw new InvalidOperationException("Invalid product.");
            }

            items.Add(new(rowId, name.ToUpperInvariant(), price * 3));
        }

        return items.Count == 64 ? new(items) : throw new InvalidOperationException("Incomplete products.");
    }

    public Primes Primes()
    {
        var count = 0;
        for (var n = 2; n <= 20000; n++)
        {
            var prime = true;
            for (var d = 2; d * d <= n; d++)
            {
                if (n % d == 0)
                {
                    prime = false;
                    break;
                }
            }

            if (prime)
            {
                count++;
            }
        }

        return new(count);
    }

    public async Task<Workflow> WorkflowAsync(string mode, CancellationToken cancellationToken)
    {
        const int query = 5;
        async Task<int> Read(int value, int delay)
        {
            await Task.Delay(delay, cancellationToken);
            return value;
        }

        return mode switch
        {
            "db" => new([await Read(1, query)]),
            "serial" => new([await Read(1, query), await Read(2, query), await Read(3, query)]),
            "parallel" => new(await Task.WhenAll(Read(1, query), Read(2, query), Read(3, query))),
            "api" => new([await Read(1, 40)]),
            _ => throw new ArgumentException("Unknown workflow.", nameof(mode)),
        };
    }

    private NpgsqlCommand Command(string sql, int id)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(id, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(id, 90000);
        var command = database.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter<int> { TypedValue = id });
        return command;
    }
}
