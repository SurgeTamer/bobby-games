namespace BobbyGames.Identity.Core;

public enum UserRole { Client, Admin }

public sealed class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public UserRole Role { get; set; } = UserRole.Client;
    public string Phone { get; set; } = "";
    public string Address { get; set; } = "";
}
