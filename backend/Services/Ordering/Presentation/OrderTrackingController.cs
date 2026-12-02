using System.Text.Json;
using BobbyGames.Ordering.Application;
using BobbyGames.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace BobbyGames.Ordering.Presentation;

[ApiController, Authorize, Route("api/orders/{id:guid}")]
public sealed class OrderTrackingController(IServiceScopeFactory scopes) : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [HttpGet("tracking")]
    public OrderTrackingDto Get(Guid id, [FromQuery] bool diagnostics) => Read(id, diagnostics);

    [HttpGet("events")]
    public async Task Stream(Guid id, [FromQuery] bool diagnostics, CancellationToken cancellationToken)
    {
        var tracking = Read(id, diagnostics);
        var revision = tracking.Events[^1].Id;
        var deadline = DateTimeOffset.UtcNow.AddMinutes(1);
        if (long.TryParse(User.FindFirst("exp")?.Value, out var expiry) && expiry > 0 && expiry < deadline.ToUnixTimeSeconds())
            deadline = DateTimeOffset.FromUnixTimeSeconds(expiry);

        Response.ContentType = "text/event-stream";
        Response.Headers.CacheControl = "no-store";
        Response.Headers["X-Accel-Buffering"] = "no";
        HttpContext.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        try
        {
            await WriteSnapshotAsync(tracking, cancellationToken);
            var heartbeat = DateTimeOffset.UtcNow.AddSeconds(15);
            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            while (await timer.WaitForNextTickAsync(cancellationToken) && DateTimeOffset.UtcNow < deadline)
            {
                tracking = Read(id, diagnostics);
                if (tracking.Events[^1].Id != revision)
                {
                    revision = tracking.Events[^1].Id;
                    await WriteSnapshotAsync(tracking, cancellationToken);
                    heartbeat = DateTimeOffset.UtcNow.AddSeconds(15);
                }
                else if (DateTimeOffset.UtcNow >= heartbeat)
                {
                    await Response.WriteAsync(": heartbeat\n\n", cancellationToken);
                    await Response.Body.FlushAsync(cancellationToken);
                    heartbeat = DateTimeOffset.UtcNow.AddSeconds(15);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
    }

    private OrderTrackingDto Read(Guid id, bool diagnostics)
    {
        using var scope = scopes.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<OrderTrackingService>();
        return service.Get(id, User.UserId(), User.IsAdmin(), diagnostics);
    }

    private async Task WriteSnapshotAsync(OrderTrackingDto tracking, CancellationToken cancellationToken)
    {
        await Response.WriteAsync($"event: tracking\ndata: {JsonSerializer.Serialize(tracking, JsonOptions)}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
