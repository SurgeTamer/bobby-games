using System.ComponentModel.DataAnnotations;
using BobbyGames.Identity.Core;
using BobbyGames.Shared;

namespace BobbyGames.Identity.Application;

public interface IIdentityStore : IUnitOfWork
{
    User? FindUser(Guid id);
    User? FindUserByEmail(string email);
    IReadOnlyList<User> GetUsers();
}
public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
public interface ITokenService { string Create(User user); }

public sealed record RegisterRequest(
    [Required, StringLength(120, MinimumLength = 1)] string Name,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128, MinimumLength = 8)] string Password);
public sealed record LoginRequest([Required, EmailAddress] string Email, [Required, StringLength(128)] string Password);
public sealed record AuthResult(string AccessToken, UserDto User);
public sealed record UserDto(Guid Id, string Name, string Email, string Role, string Phone, string Address);
public sealed record UpdateUserRequest(
    [Required, StringLength(120)] string Name,
    [Required(AllowEmptyStrings = true), StringLength(40)] string Phone,
    [Required(AllowEmptyStrings = true), StringLength(500)] string Address);
public sealed record ChangeRoleRequest([Required, RegularExpression("^(admin|client)$")] string Role);

public static class DtoMappings
{
    public static UserDto ToDto(this User user) => new(user.Id, user.Name, user.Email, user.Role.ToString().ToLowerInvariant(), user.Phone, user.Address);
}
