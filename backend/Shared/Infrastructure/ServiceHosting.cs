using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace BobbyGames.Shared.Infrastructure;

public static class ServiceHosting
{
    public static void AddService<TDb>(this WebApplicationBuilder builder, string serviceName) where TDb : ServiceDbContext
    {
        builder.Configuration["ServiceName"] = serviceName;
        var configuredConnection = builder.Configuration.GetConnectionString("Database")
            ?? throw new InvalidOperationException("ConnectionStrings:Database is required");
        var connection = new NpgsqlConnectionStringBuilder(configuredConnection)
        {
            Timeout = 3,
            CommandTimeout = 10
        }.ConnectionString;
        builder.Services.AddDbContext<TDb>(options => options.UseNpgsql(connection));
        builder.Services.AddControllers();
        builder.Services.AddExceptionHandler<ServiceExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddHealthChecks().AddTypeActivatedCheck<DatabaseAvailability>(
            "postgres", failureStatus: HealthStatus.Unhealthy, tags: ["ready"],
            timeout: TimeSpan.FromSeconds(2), args: [connection]);

        var rsa = RSA.Create();
        rsa.ImportFromPem(File.ReadAllText(builder.Configuration["Jwt:PublicKeyPath"]
            ?? throw new InvalidOperationException("Jwt:PublicKeyPath is required")));
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true, ValidIssuer = "BobbyGames.Identity",
                ValidateAudience = true, ValidAudience = "BobbyGames.Web",
                ValidateIssuerSigningKey = true, IssuerSigningKey = new RsaSecurityKey(rsa),
                ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "sub", RoleClaimType = "role",
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256]
            };
        });
        builder.Services.AddAuthorization();
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
        });
    }

    public static void UseService(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();
        app.MapControllers();
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });
    }

    public static async Task InitializeDatabaseAsync<TDb>(this WebApplication app, Func<IServiceProvider, Task>? seed = null)
        where TDb : ServiceDbContext
    {
        // EnsureCreated is sufficient for the initial microservice schema. Existing monolith DB is never reused.
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await using var scope = app.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TDb>().Database.EnsureCreatedAsync();
                if (seed is not null) await seed(scope.ServiceProvider);
                return;
            }
            catch (NpgsqlException) when (attempt < 9) { await Task.Delay(TimeSpan.FromSeconds(3)); }
        }
    }

}

public sealed class ServiceExceptionHandler(ILogger<ServiceExceptionHandler> logger) : Microsoft.AspNetCore.Diagnostics.IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            UnauthorizedAccessException => 401,
            ValidationException => 400,
            ForbiddenException => 403,
            NotFoundException => 404,
            ConflictException => 409,
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } => 409,
            HttpRequestException or TimeoutException => 503,
            _ when DatabaseAvailability.IsTransient(exception) => 503,
            _ => 500
        };
        if (status == 503) context.Response.Headers.RetryAfter = "2";
        if (status >= 500) logger.LogError(exception, "Request failed, trace {TraceId}", context.TraceIdentifier);
        await Results.Problem(statusCode: status,
            title: status switch { 500 => "Внутренняя ошибка сервера", 503 => "Сервис временно недоступен", 409 when exception is DbUpdateException => "Конфликт данных", _ => exception.Message },
            extensions: new Dictionary<string, object?> { ["traceId"] = context.TraceIdentifier }).ExecuteAsync(context);
        return true;
    }
}

// Retry GET only; commands are made idempotent by their application handlers.
public sealed class ReadRetryHandler : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Get || request.Content is not null)
            return await base.SendAsync(request, cancellationToken);

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                using var copy = new HttpRequestMessage(request.Method, request.RequestUri)
                {
                    Version = request.Version,
                    VersionPolicy = request.VersionPolicy
                };
                foreach (var header in request.Headers)
                    copy.Headers.TryAddWithoutValidation(header.Key, header.Value);
                var response = await base.SendAsync(copy, cancellationToken);
                if (attempt >= 1 || (int)response.StatusCode < 500) return response;
                response.Dispose();
            }
            catch (HttpRequestException) when (attempt < 1) { }
            await Task.Delay(200, cancellationToken);
        }
    }
}
