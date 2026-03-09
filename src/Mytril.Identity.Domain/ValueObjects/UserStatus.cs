using Mytril.Identity.Domain.Enums;

namespace Mytril.Identity.Domain.ValueObjects;

public record UserStatus
{
    public UserStatusEnum Value { get; }

    public UserStatus(UserStatusEnum value) => Value = value;

    public static implicit operator UserStatusEnum(UserStatus s) => s.Value;
}
