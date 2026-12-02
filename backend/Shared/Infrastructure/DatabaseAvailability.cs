using System.Net.Sockets;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace BobbyGames.Shared.Infrastructure;

internal sealed class DatabaseAvailability(string connectionString) : IHealthCheck
{
    public static bool IsTransient(Exception? exception) => exception switch
    {
        NpgsqlException { IsTransient: true } or SocketException or TimeoutException => true,
        // Npgsql 8 can report a cached lack of writable hosts without a SQLSTATE or inner exception.
        NpgsqlException { Message: "No suitable host was found." } => true,
        AggregateException aggregate => aggregate.InnerExceptions.Any(IsTransient),
        null => false,
        _ => IsTransient(exception.InnerException)
    };

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1", connection);
            await command.ExecuteScalarAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("Database unavailable");
        }
    }
}
