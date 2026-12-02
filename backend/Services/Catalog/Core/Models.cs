namespace BobbyGames.Catalog.Core;

public sealed class Category
{
    public required string Id { get; set; }
    public required string Title { get; set; }
}

public sealed class Game
{
    public required string Id { get; set; }
    public required string Title { get; set; }
    public required string Tag { get; set; }
    public required string Meta { get; set; }
    public decimal Price { get; set; }
    public required string Media { get; set; }
    public bool IsFeatured { get; set; }
    public string[] Cats { get; set; } = [];
    public int Stock { get; set; } = 20;
    public int Reserved { get; set; }
}

public enum ReservationStatus { Reserved, Committed, Released, Rejected }

public sealed class Reservation
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public ReservationStatus Status { get; set; }
    public List<ReservationLine> Items { get; set; } = [];
}

public sealed class ReservationLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationId { get; set; }
    public required string GameId { get; set; }
    public required string Title { get; set; }
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}
