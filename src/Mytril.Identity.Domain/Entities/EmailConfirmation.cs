namespace Mytril.Identity.Domain.Entities;

public class EmailConfirmation
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public bool IsUsed { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private EmailConfirmation() { }

    public static EmailConfirmation Create(Guid userId, string tokenHash, TimeSpan ttl) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = DateTime.UtcNow.Add(ttl),
            IsUsed = false,
            CreatedAt = DateTime.UtcNow
        };

    public bool IsValid => !IsUsed && ExpiresAt > DateTime.UtcNow;

    public void MarkUsed() => IsUsed = true;
}
