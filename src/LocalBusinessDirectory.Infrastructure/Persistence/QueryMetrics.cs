using System.Data.Common;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LocalBusinessDirectory.Infrastructure.Persistence;

/// <summary>Consultas SQL ejecutadas durante la petición actual (diagnóstico de rendimiento).</summary>
public sealed class QueryMetrics
{
    private static readonly AsyncLocal<QueryMetrics?> CurrentHolder = new();
    private int _count;
    private long _ticks;

    /// <summary>Valor actual.</summary>
    public static QueryMetrics? Current => CurrentHolder.Value;

    /// <summary>Cantidad.</summary>
    public int Count => _count;

    /// <summary>Duración en milisegundos.</summary>
    public double ElapsedMs => _ticks * 1000.0 / Stopwatch.Frequency;

    /// <summary>Empieza a medir el flujo asíncrono actual (una petición HTTP).</summary>
    /// <returns>Los datos solicitados (<see cref="QueryMetrics"/>).</returns>
    public static QueryMetrics Begin() => CurrentHolder.Value = new QueryMetrics();

    internal void Record(long ticks)
    {
        Interlocked.Increment(ref _count);
        Interlocked.Add(ref _ticks, ticks);
    }
}

/// <summary>Cuenta y cronometra cada comando enviado a PostgreSQL.</summary>
public sealed class QueryMetricsInterceptor : DbCommandInterceptor
{
    /// <inheritdoc />
    public override DbDataReader ReaderExecuted(DbCommand command, CommandExecutedEventData eventData, DbDataReader result)
    {
        Track(eventData);
        return result;
    }

    /// <inheritdoc />
    public override ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData, DbDataReader result, CancellationToken cancellationToken = default)
    {
        Track(eventData);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override ValueTask<int> NonQueryExecutedAsync(DbCommand command, CommandExecutedEventData eventData, int result, CancellationToken cancellationToken = default)
    {
        Track(eventData);
        return ValueTask.FromResult(result);
    }

    /// <inheritdoc />
    public override ValueTask<object?> ScalarExecutedAsync(DbCommand command, CommandExecutedEventData eventData, object? result, CancellationToken cancellationToken = default)
    {
        Track(eventData);
        return ValueTask.FromResult(result);
    }

    private static void Track(CommandExecutedEventData data) =>
        QueryMetrics.Current?.Record((long)(data.Duration.TotalSeconds * Stopwatch.Frequency));
}
