namespace BobbyGames.Catalog.Core;

public enum DemoGameKind { Forest, Beacons, Auction }

internal static class DemoRules
{
    public const int GridWidth = 4;
    public const int AuctionBudget = 10;
    public static IReadOnlyList<int> AuctionLots { get; } = Array.AsReadOnly<int>([4, 7, 9, 12]);

    private static readonly DemoTile[] OriginalForest =
    [
        new("Рубин", "камень", 4), new("Лунный камень", "камень", 1),
        new("Черника", "ягода", 3), new("Малина", "ягода", 2),
        new("Перо совы", "перо", 4), new("Перо сойки", "перо", 1)
    ];

    private static readonly DemoTile[][] ForestPools =
    [
        [OriginalForest[0], OriginalForest[1], new("Янтарь", "камень", 3), new("Кварц", "камень", 2)],
        [OriginalForest[2], OriginalForest[3], new("Морошка", "ягода", 4), new("Брусника", "ягода", 1)],
        [OriginalForest[4], OriginalForest[5], new("Перо сороки", "перо", 3), new("Перо дрозда", "перо", 2)]
    ];

    private static readonly DemoTile[] Islands = new[] { 2, 1, 3, 2, 1, 3, 1, 2, 2, 1, 3, 1, 2, 3, 1, 2 }
        .Select((points, index) => new DemoTile($"Остров {index + 1}", "остров", points)).ToArray();

    public static IReadOnlyList<DemoTile> Board(DemoGameKind game, int seed)
    {
        if (game == DemoGameKind.Beacons) return Islands;
        if (game == DemoGameKind.Auction) return [];
        if (seed == 0) return OriginalForest;

        // Keep the deck stable for a saved room, with three finds of each kind.
        var random = new Random(seed);
        return ForestPools.SelectMany(pool => pool.OrderBy(_ => random.Next()).Take(3))
            .OrderBy(_ => random.Next()).ToArray();
    }

    public static int ForestBonus(IEnumerable<DemoTile> picked, bool original)
    {
        var counts = picked.GroupBy(tile => tile.Kind).Select(group => group.Count()).ToArray();
        var set = counts.Length == 3;
        if (original) return set ? 3 : 0;
        // A find contributes to one combination. At most four finds belong to a player.
        return Math.Max(set ? 6 : 0, counts.Sum(count => count / 2) * 3);
    }

    public static IEnumerable<int> AdjacentIslands(int index)
    {
        if (index % GridWidth > 0) yield return index - 1;
        if (index % GridWidth < GridWidth - 1) yield return index + 1;
        if (index >= GridWidth) yield return index - GridWidth;
        if (index < GridWidth * (GridWidth - 1)) yield return index + GridWidth;
    }
}
