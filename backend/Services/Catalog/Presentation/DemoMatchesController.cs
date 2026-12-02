using BobbyGames.Catalog.Application;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;

namespace BobbyGames.Catalog.Presentation;

[ApiController, Route("api/demo-matches")]
public sealed class DemoMatchesController(DemoMatchService service, IHubContext<DemoMatchHub> hub) : ControllerBase
{
    [HttpPost, EnableRateLimiting("demo-rooms")]
    public async Task<ActionResult<DemoPlayerDto>> Create(DemoCreateRequest request, CancellationToken cancellationToken)
    {
        var player = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = player.Match.Id }, player);
    }

    [HttpGet("{id:guid}")]
    public ActionResult<DemoMatchDto> Get(Guid id) => Ok(service.Get(id));

    [HttpPost("{id:guid}/join"), EnableRateLimiting("demo-rooms")]
    public async Task<DemoPlayerDto> Join(Guid id, DemoJoinRequest request, CancellationToken cancellationToken)
    {
        var player = await service.JoinAsync(id, request.PlayerKey, cancellationToken);
        await PublishAsync(player.Match);
        return player;
    }

    [HttpPost("{id:guid}/moves")]
    public async Task<DemoMatchDto> Move(Guid id, DemoMoveRequest request, CancellationToken cancellationToken)
    {
        var match = await service.MoveAsync(id, request, cancellationToken);
        await PublishAsync(match);
        return match;
    }

    [HttpPost("{id:guid}/bids")]
    public async Task<DemoMatchDto> Bid(Guid id, DemoBidRequest request, CancellationToken cancellationToken)
    {
        var match = await service.BidAsync(id, request, cancellationToken);
        await PublishAsync(match);
        return match;
    }

    private Task PublishAsync(DemoMatchDto match) =>
        hub.Clients.Group(DemoMatchHub.Group(match.Id)).SendAsync("MatchChanged", match);
}

public sealed class DemoMatchHub(DemoMatchService service) : Hub
{
    public async Task<DemoMatchDto> Watch(Guid id)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(id), Context.ConnectionAborted);
        return service.Get(id);
    }

    internal static string Group(Guid id) => $"demo:{id:D}";
}
