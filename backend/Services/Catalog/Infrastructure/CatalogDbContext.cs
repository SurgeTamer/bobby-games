using BobbyGames.Catalog.Application;
using BobbyGames.Catalog.Core;
using BobbyGames.Shared.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BobbyGames.Catalog.Infrastructure;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : MessagingDbContext(options), ICatalogStore, IDemoMatchStore
{
    public DbSet<Game> Games => Set<Game>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<DemoMatch> DemoMatches => Set<DemoMatch>();
    public DemoMatch? FindMatch(Guid id) => DemoMatches.SingleOrDefault(x => x.Id == id);
    public Game? FindGame(string id) => Games.SingleOrDefault(x => x.Id == id);
    public Category? FindCategory(string id) => Categories.SingleOrDefault(x => x.Id == id);
    public Reservation? FindReservation(Guid orderId) => Reservations.SingleOrDefault(x => x.Id == orderId);
    public IReadOnlyList<Game> GetGamesByIds(string[] ids) => Games.Where(x => ids.Contains(x.Id)).ToArray();
    public IReadOnlyList<Category> GetCategories() => Categories.OrderBy(x => x.Title).ToArray();
    public bool IsCategoryInUse(string id) => Games.Any(x => x.Cats.Contains(id));
    public bool HasReservations(string gameId) => Reservations.Any(x => x.Items.Any(item => item.GameId == gameId));

    public IReadOnlyList<Game> GetGames(string? query, string? category, string? tag)
    {
        var games = Games.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
            games = games.Where(x => x.Title.ToLower().Contains(query.ToLower()));
        if (!string.IsNullOrWhiteSpace(category)) games = games.Where(x => x.Cats.Contains(category));
        if (!string.IsNullOrWhiteSpace(tag)) games = games.Where(x => x.Tag.ToLower() == tag.ToLower());
        return games.OrderBy(x => x.Title).ToArray();
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        var demoMatch = model.Entity<DemoMatch>();
        demoMatch.Ignore(x => x.Tiles);
        demoMatch.Property(x => x.Game).HasConversion<string>();
        model.Entity<Game>().Property(x => x.Cats).HasColumnType("text[]");
        model.Entity<Game>().Property(x => x.Price).HasPrecision(12, 2);
        model.Entity<Game>().ToTable(t => t.HasCheckConstraint("CK_Game_Stock", "\"Stock\" >= 0 AND \"Reserved\" >= 0 AND \"Reserved\" <= \"Stock\""));
        model.Entity<Reservation>().Property(x => x.Status).HasConversion<string>();
        model.Entity<Reservation>().Navigation(x => x.Items).AutoInclude();
        model.Entity<ReservationLine>().Property(x => x.Price).HasPrecision(12, 2);
    }
}
