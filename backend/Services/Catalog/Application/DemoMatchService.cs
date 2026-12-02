using System.Security.Cryptography;
using BobbyGames.Catalog.Core;
using BobbyGames.Shared;

namespace BobbyGames.Catalog.Application;

public interface IDemoMatchStore : IUnitOfWork
{
    DemoMatch? FindMatch(Guid id);
}

public sealed record DemoTileDto(int Id, string Name, string Kind, int Points, string? Owner, string? Influence);
public sealed record DemoAuctionResultDto(int Round, int Points, int HostBid, int GuestBid, string? Winner);
public sealed record DemoAuctionDto(int? Round, int? LotPoints, IReadOnlyList<int> LotValues, int HostCoins, int GuestCoins,
    bool HostHasBid, bool GuestHasBid, IReadOnlyList<DemoAuctionResultDto> Results);
public sealed record DemoMatchDto(Guid Id, string Game, int Version, string Status, string? Turn,
    int MoveCount, int MoveLimit, int HostScore, int GuestScore, IReadOnlyList<DemoTileDto> Tiles, DemoAuctionDto? Auction);
public sealed record DemoPlayerDto(string Seat, DemoMatchDto Match);
public sealed record DemoCreateRequest(Guid PlayerKey, string Game = "forest");
public sealed record DemoJoinRequest(Guid PlayerKey);
public sealed record DemoMoveRequest(Guid PlayerKey, int Tile, int Version);
public sealed record DemoBidRequest(Guid PlayerKey, int Coins, int Round);

public sealed class DemoMatchService(IDemoMatchStore store)
{
    public DemoMatchDto Get(Guid id) => ToDto(Find(id));

    public async Task<DemoPlayerDto> CreateAsync(DemoCreateRequest request, CancellationToken cancellationToken)
    {
        var game = request.Game switch
        {
            "forest" => DemoGameKind.Forest,
            "beacons" => DemoGameKind.Beacons,
            "auction" => DemoGameKind.Auction,
            _ => throw new ValidationException("Неизвестная игра")
        };
        var match = new DemoMatch
        {
            Game = game, HostKeyHash = HashKey(request.PlayerKey),
            BoardSeed = RandomNumberGenerator.GetInt32(1, int.MaxValue)
        };
        store.Add(match);
        await store.SaveChangesAsync(cancellationToken);
        return new("host", ToDto(match));
    }

    public Task<DemoPlayerDto> JoinAsync(Guid id, Guid key, CancellationToken cancellationToken) =>
        store.AtomicAsync("demo:" + id, () =>
        {
            var match = Find(id);
            var hash = HashKey(key);
            var existing = FindSeat(match, hash);
            if (existing is { } seat) return Task.FromResult(new DemoPlayerDto(SeatName(seat), ToDto(match)));
            if (match.GuestKeyHash is not null) throw new ConflictException("В партии уже два игрока");
            match.Join(hash);
            return Task.FromResult(new DemoPlayerDto("guest", ToDto(match)));
        }, cancellationToken);

    public Task<DemoMatchDto> MoveAsync(Guid id, DemoMoveRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("demo:" + id, () =>
        {
            var match = Find(id);
            var player = FindSeat(match, HashKey(request.PlayerKey))
                ?? throw new ForbiddenException("Ход доступен участникам партии");
            if (match.Game == DemoGameKind.Auction) throw new ConflictException("В этой партии нужно сделать ставку");
            if (match.Version != request.Version) throw new ConflictException("Партия уже обновилась. Проверьте поле");
            if (match.CurrentTurn != player) throw new ConflictException("Сейчас нельзя сделать ход");
            if (!match.CanPick(request.Tile)) throw new ConflictException("Эта клетка недоступна");
            match.Pick(player, request.Tile);
            return Task.FromResult(ToDto(match));
        }, cancellationToken);

    public Task<DemoMatchDto> BidAsync(Guid id, DemoBidRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("demo:" + id, () =>
        {
            var match = Find(id);
            var player = FindSeat(match, HashKey(request.PlayerKey))
                ?? throw new ForbiddenException("Ставка доступна участникам партии");
            if (match.Game != DemoGameKind.Auction || !match.HasGuest || match.IsFinished)
                throw new ConflictException("Сейчас нельзя сделать ставку");
            if (request.Round != match.ResolvedRounds + 1 || match.HasBid(player))
                throw new ConflictException("Для этого раунда ставка уже принята или раунд сменился");
            if (request.Coins < 0 || request.Coins > match.CoinsOf(player))
                throw new ValidationException("Ставка должна быть в пределах вашего бюджета");
            match.Bid(player, request.Coins);
            return Task.FromResult(ToDto(match));
        }, cancellationToken);

    private DemoMatch Find(Guid id) => store.FindMatch(id) ?? throw new NotFoundException("Партия не найдена");

    private static string HashKey(Guid key)
    {
        if (key == Guid.Empty) throw new ValidationException("Укажите ключ игрока");
        return Convert.ToHexString(SHA256.HashData(key.ToByteArray()));
    }

    private static DemoSeat? FindSeat(DemoMatch match, string hash) =>
        match.HostKeyHash == hash ? DemoSeat.Host : match.GuestKeyHash == hash ? DemoSeat.Guest : null;

    private static string SeatName(DemoSeat seat) => seat == DemoSeat.Host ? "host" : "guest";

    private static string? OptionalSeatName(DemoSeat? seat) => seat is { } value ? SeatName(value) : null;

    private static DemoMatchDto ToDto(DemoMatch match) => new(match.Id, match.Game.ToString().ToLowerInvariant(), match.Version,
        match.IsFinished ? "finished" : match.HasGuest ? "playing" : "waiting", OptionalSeatName(match.CurrentTurn),
        match.MoveCount, match.MoveLimit, match.ScoreOf(DemoSeat.Host), match.ScoreOf(DemoSeat.Guest),
        match.Tiles.Select((tile, index) =>
        {
            var influence = match.InfluenceAt(index);
            return new DemoTileDto(index, tile.Name, tile.Kind, tile.Points, OptionalSeatName(match.OwnerOf(index)),
                influence.Contested ? "contested" : OptionalSeatName(influence.Seat));
        }).ToArray(),
        match.Game == DemoGameKind.Auction ? ToAuction(match) : null);

    private static DemoAuctionDto ToAuction(DemoMatch match) => new(
        match.IsFinished ? null : match.ResolvedRounds + 1, match.CurrentLot, DemoRules.AuctionLots,
        match.CoinsOf(DemoSeat.Host), match.CoinsOf(DemoSeat.Guest),
        match.HasBid(DemoSeat.Host), match.HasBid(DemoSeat.Guest),
        Enumerable.Range(0, match.ResolvedRounds).Select(index =>
        {
            var result = match.ResultAt(index);
            return new DemoAuctionResultDto(index + 1, result.Points, result.HostBid, result.GuestBid, OptionalSeatName(result.Winner));
        }).ToArray());
}
