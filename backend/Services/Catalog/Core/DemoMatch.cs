using System.Numerics;

namespace BobbyGames.Catalog.Core;

public enum DemoSeat { Host, Guest }

public sealed record DemoTile(string Name, string Kind, int Points);

public sealed class DemoMatch
{
    private IReadOnlyList<DemoTile>? tiles;

    public Guid Id { get; init; } = Guid.NewGuid();
    public DemoGameKind Game { get; init; } = DemoGameKind.Forest;
    public int BoardSeed { get; init; }
    public required string HostKeyHash { get; init; }
    public string? GuestKeyHash { get; private set; }
    public int HostTiles { get; private set; }
    public int GuestTiles { get; private set; }
    public int Version { get; private set; }
    public int[] HostBids { get; private set; } = [];
    public int[] GuestBids { get; private set; } = [];

    public IReadOnlyList<DemoTile> Tiles => tiles ??= DemoRules.Board(Game, BoardSeed);
    public bool HasGuest => GuestKeyHash is not null;
    public int MoveLimit => Game == DemoGameKind.Forest && BoardSeed == 0 ? 6 : 8;
    public int MoveCount => BitOperations.PopCount((uint)(HostTiles | GuestTiles));
    public bool IsFinished => Game == DemoGameKind.Auction ? ResolvedRounds == DemoRules.AuctionLots.Count : MoveCount == MoveLimit;
    public DemoSeat? CurrentTurn => !HasGuest || IsFinished || Game == DemoGameKind.Auction ? null :
        MoveCount % 2 == 0 ? DemoSeat.Host : DemoSeat.Guest;
    public int ResolvedRounds => Math.Min(HostBids.Length, GuestBids.Length);
    public int? CurrentLot => Game == DemoGameKind.Auction && !IsFinished ? DemoRules.AuctionLots[ResolvedRounds] : null;

    public void Join(string keyHash)
    {
        GuestKeyHash = keyHash;
        Version++;
    }

    public bool CanPick(int tile) => tile >= 0 && tile < Tiles.Count && ((HostTiles | GuestTiles) & (1 << tile)) == 0;

    public void Pick(DemoSeat seat, int tile)
    {
        if (seat == DemoSeat.Host) HostTiles |= 1 << tile;
        else GuestTiles |= 1 << tile;
        Version++;
    }

    public DemoSeat? OwnerOf(int tile) => (HostTiles & (1 << tile)) != 0 ? DemoSeat.Host :
        (GuestTiles & (1 << tile)) != 0 ? DemoSeat.Guest : null;

    public (DemoSeat? Seat, bool Contested) InfluenceAt(int tile)
    {
        if (Game != DemoGameKind.Beacons) return (null, false);
        if (OwnerOf(tile) is { } owner) return (owner, false);
        var neighbors = DemoRules.AdjacentIslands(tile).Select(OwnerOf).ToArray();
        var host = neighbors.Contains(DemoSeat.Host);
        var guest = neighbors.Contains(DemoSeat.Guest);
        return (host == guest ? null : host ? DemoSeat.Host : DemoSeat.Guest, host && guest);
    }

    public int ScoreOf(DemoSeat seat)
    {
        if (Game == DemoGameKind.Auction)
            return Enumerable.Range(0, ResolvedRounds).Where(index => WinnerAt(index) == seat)
                .Sum(index => DemoRules.AuctionLots[index]);
        if (Game == DemoGameKind.Beacons)
        {
            var indices = Enumerable.Range(0, Tiles.Count);
            var territory = indices.Where(index => InfluenceAt(index).Seat == seat).Sum(index => Tiles[index].Points);
            var links = indices.Where(index => OwnerOf(index) == seat)
                .Sum(index => DemoRules.AdjacentIslands(index).Count(neighbor => neighbor > index && OwnerOf(neighbor) == seat));
            return territory + links;
        }
        var picked = Tiles.Where((_, index) => OwnerOf(index) == seat).ToArray();
        return picked.Sum(tile => tile.Points) + DemoRules.ForestBonus(picked, BoardSeed == 0);
    }

    public bool HasBid(DemoSeat seat) => BidsOf(seat).Length > ResolvedRounds;
    // Only completed rounds affect the public balance, so a pending bid stays secret.
    public int CoinsOf(DemoSeat seat) => DemoRules.AuctionBudget - BidsOf(seat).Take(ResolvedRounds).Sum();

    public void Bid(DemoSeat seat, int coins)
    {
        if (seat == DemoSeat.Host) HostBids = [.. HostBids, coins];
        else GuestBids = [.. GuestBids, coins];
        Version++;
    }

    public (int Points, int HostBid, int GuestBid, DemoSeat? Winner) ResultAt(int index) =>
        (DemoRules.AuctionLots[index], HostBids[index], GuestBids[index], WinnerAt(index));

    private DemoSeat? WinnerAt(int index) => HostBids[index] == GuestBids[index] ? null :
        HostBids[index] > GuestBids[index] ? DemoSeat.Host : DemoSeat.Guest;
    private int[] BidsOf(DemoSeat seat) => seat == DemoSeat.Host ? HostBids : GuestBids;
}
