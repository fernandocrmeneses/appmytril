using Mytril.Identity.Domain.Enums;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Domain.Entities;

public class User : AggregateRoot, ISoftDeletable
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public Email Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public UserStatusEnum Status { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    private User() { }

    public static User Create(string name, Email email, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = passwordHash,
            Status = UserStatusEnum.PendingConfirmation,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void ConfirmEmail()
    {
        if (IsDeleted) throw new DomainValidationException("User is deleted.");
        EmailConfirmed = true;
        Status = UserStatusEnum.Active;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete(Guid deletedBy)
    {
        if (IsDeleted) return;
        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;
        AddDomainEvent(new EntitySoftDeletedEvent(nameof(User), Id, deletedBy));
        UpdatedAt = DateTime.UtcNow;
    }

    public void EnsureCanAuthenticate()
    {
        if (IsDeleted)
            throw new InvalidCredentialsException();
        if (!EmailConfirmed)
            throw new EmailNotConfirmedException();
        if (Status == UserStatusEnum.Inactive)
            throw new UserInactiveException();
        if (Status == UserStatusEnum.Blocked)
            throw new UserBlockedException();
    }
}
