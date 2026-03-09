using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Domain.Entities;

public class Session
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid TenantProductId { get; private set; }
    public AccessContext AccessContext { get; private set; } = default!;
    public string RefreshTokenHash { get; private set; } = default!;
    public string IpAddress { get; private set; } = default!;
    public string UserAgent { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Session() { }

    public static Session Create(
        Guid userId, Guid tenantId, Guid tenantProductId,
        AccessContext context, string refreshTokenHash,
        string ipAddress, string userAgent, TimeSpan ttl) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantId = tenantId,
            TenantProductId = tenantProductId,
            AccessContext = context,
            RefreshTokenHash = refreshTokenHash,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ExpiresAt = DateTime.UtcNow.Add(ttl),
            CreatedAt = DateTime.UtcNow
        };

    public bool IsActive => RevokedAt == null && ExpiresAt > DateTime.UtcNow;

    public void Revoke()
    {
        if (RevokedAt.HasValue) return;
        RevokedAt = DateTime.UtcNow;
    }
}
