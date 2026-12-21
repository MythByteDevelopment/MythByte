using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class User : Entity
{
    public required string Username { get; set; }
    public required string Email { get; set; }
    public required string HashedPassword { get; set; }
    public UserRole Role { get; set; } = UserRole.Player;
}
