using Mytril.Identity.Domain.Entities;

namespace Mytril.Identity.Domain.Repositories;

public interface IEmailConfirmationRepository
{
    Task AddAsync(EmailConfirmation confirmation, CancellationToken ct = default);
    Task<EmailConfirmation?> FindByTokenHashAsync(string hash, CancellationToken ct = default);
    Task MarkUsedAsync(Guid confirmationId, CancellationToken ct = default);
}
