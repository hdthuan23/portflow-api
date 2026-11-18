using Dapper;

using PortFlow.Shared.Persistence;

namespace PortFlow.Pricing.Infrastructure;

/// <summary>
/// Lightweight Dapper data-access helper sharing the scoped <see cref="DbSession"/> connection and transaction.
/// </summary>
public sealed class PricingStore(DbSession session)
{
    public async Task<List<T>> QueryAsync<T>(string sql, object? args = null, CancellationToken ct = default)
    {
        var conn = await session.OpenAsync(ct);
        var rows = await conn.QueryAsync<T>(
            new CommandDefinition(sql, args, session.Transaction, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? args = null, CancellationToken ct = default)
    {
        var conn = await session.OpenAsync(ct);
        return await conn.QuerySingleOrDefaultAsync<T>(
            new CommandDefinition(sql, args, session.Transaction, cancellationToken: ct));
    }

    public async Task<int> ExecuteAsync(string sql, object? args = null, CancellationToken ct = default)
    {
        var conn = await session.OpenAsync(ct);
        return await conn.ExecuteAsync(
            new CommandDefinition(sql, args, session.Transaction, cancellationToken: ct));
    }
}
