using BobbyGames.Shared;
using BobbyGames.Catalog.Core;

namespace BobbyGames.Catalog.Application;

public sealed class CatalogService(ICatalogStore store)
{
    public IReadOnlyList<GameDto> GetGames(string? query, string? category, string? tag) =>
        store.GetGames(query, category, tag).Select(x => x.ToDto()).ToArray();

    public GameDto GetGame(string id) => FindGame(id).ToDto();

    public Task<GameDto> CreateGameAsync(SaveGameRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        Validate(request);
        if (store.FindGame(request.Id.Trim()) is not null) throw new ConflictException("Игра уже существует");
        var game = ToEntity(request);
        store.Add(game);

        return Task.FromResult(game.ToDto());
    }, cancellationToken);

    public Task<GameDto> UpdateGameAsync(string id, SaveGameRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        Validate(request);
        var game = FindGame(id);
        if (request.Stock < game.Reserved) throw new ConflictException("Остаток не может быть меньше резерва");
        game.Stock = request.Stock;
        game.Title = request.Title.Trim();
        game.Cats = request.Cats.Distinct().ToArray();
        game.Tag = request.Tag.Trim();
        game.Meta = request.Meta.Trim();
        game.Price = request.Price;
        game.Media = request.Media.Trim();
        game.IsFeatured = request.IsFeatured;

        return Task.FromResult(game.ToDto());
    }, cancellationToken);

    public Task DeleteGameAsync(string id, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        if (store.HasReservations(id))
            throw new ConflictException("Игра используется в заказах; измените остаток вместо удаления");
        store.Remove(FindGame(id));
        return Task.FromResult(true);
    }, cancellationToken);

    public IReadOnlyList<CategoryDto> GetCategories() => store.GetCategories().Select(x => x.ToDto()).ToArray();

    public Task<CategoryDto> CreateCategoryAsync(SaveCategoryRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        Validate(request);
        if (store.FindCategory(request.Id.Trim()) is not null) throw new ConflictException("Категория уже существует");
        var category = new Category { Id = request.Id.Trim(), Title = request.Title.Trim() };
        store.Add(category);

        return Task.FromResult(category.ToDto());
    }, cancellationToken);

    public Task<CategoryDto> UpdateCategoryAsync(string id, SaveCategoryRequest request, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        Validate(request);
        var category = FindCategory(id);
        category.Title = request.Title.Trim();

        return Task.FromResult(category.ToDto());
    }, cancellationToken);

    public Task DeleteCategoryAsync(string id, CancellationToken cancellationToken) =>
        store.AtomicAsync("catalog-stock", () =>
    {
        var category = FindCategory(id);
        if (store.IsCategoryInUse(id)) throw new ConflictException("Категория используется в каталоге");
        store.Remove(category);
        return Task.FromResult(true);
    }, cancellationToken);

    private Game FindGame(string id) => store.FindGame(id) ?? throw new NotFoundException("Игра не найдена");
    private Category FindCategory(string id) => store.FindCategory(id) ?? throw new NotFoundException("Категория не найдена");

    private void Validate(SaveGameRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Title) || request.Price <= 0)
            throw new ValidationException("Проверьте id, название и цену игры");
        if (request.Cats.Length == 0 || request.Cats.Any(id => store.FindCategory(id) is null))
            throw new ValidationException("Укажите существующие категории");
    }

    private static void Validate(SaveCategoryRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Id) || string.IsNullOrWhiteSpace(request.Title))
            throw new ValidationException("Id и название обязательны");
    }

    private static Game ToEntity(SaveGameRequest request) => new()
    {
        Id = request.Id.Trim(), Title = request.Title.Trim(), Cats = request.Cats.Distinct().ToArray(),
        Tag = request.Tag.Trim(), Meta = request.Meta.Trim(), Price = request.Price,
        Media = request.Media.Trim(), IsFeatured = request.IsFeatured, Stock = request.Stock
    };
}
