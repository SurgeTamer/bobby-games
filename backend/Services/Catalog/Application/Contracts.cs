using System.ComponentModel.DataAnnotations;
using BobbyGames.Catalog.Core;
using BobbyGames.Shared;

namespace BobbyGames.Catalog.Application;

public interface ICatalogStore : IUnitOfWork
{
    Game? FindGame(string id);
    Category? FindCategory(string id);
    Reservation? FindReservation(Guid orderId);
    IReadOnlyList<Game> GetGames(string? query, string? category, string? tag);
    IReadOnlyList<Game> GetGamesByIds(string[] ids);
    IReadOnlyList<Category> GetCategories();
    bool IsCategoryInUse(string id);
    bool HasReservations(string gameId);
}

public sealed record SaveGameRequest(
    [Required, StringLength(80)] string Id,
    [Required, StringLength(200)] string Title,
    [Required, MinLength(1)] string[] Cats,
    [Required(AllowEmptyStrings = true), StringLength(80)] string Tag,
    [Required, StringLength(200)] string Meta,
    [Range(typeof(decimal), "0.01", "1000000")] decimal Price,
    [Required, RegularExpression("^(peri|acid|cream)$")] string Media,
    bool IsFeatured = false,
    [Range(0, 1000000)] int Stock = 20);
public sealed record GameDto(string Id, string Title, string[] Cats, string Tag, string Meta, decimal Price, string Media, bool IsFeatured, int Available);
public sealed record SaveCategoryRequest([Required, StringLength(80)] string Id, [Required, StringLength(120)] string Title);
public sealed record CategoryDto(string Id, string Title);

public static class DtoMappings
{
    public static GameDto ToDto(this Game game) => new(game.Id, game.Title, game.Cats, game.Tag, game.Meta, game.Price, game.Media, game.IsFeatured, game.Stock - game.Reserved);
    public static CategoryDto ToDto(this Category category) => new(category.Id, category.Title);
}
