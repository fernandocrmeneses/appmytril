using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Enums;

namespace Mytril.Identity.Application.DTOs;

public record UserDto(
    Guid Id,
    string Name,
    string Email,
    UserStatusEnum Status,
    bool EmailConfirmed,
    DateTime? LastLoginAt
)
{
    public static UserDto From(User user) =>
        new(user.Id, user.Name, user.Email.Value, user.Status, user.EmailConfirmed, user.LastLoginAt);
}
