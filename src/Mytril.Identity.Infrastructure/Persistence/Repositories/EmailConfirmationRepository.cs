using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class EmailConfirmationRepository(IdentityDbContext dbContext) : IEmailConfirmationRepository
{
    public async Task AddAsync(EmailConfirmation confirmation, CancellationToken ct = default) =>
        await dbContext.EmailConfirmations.AddAsync(confirmation, ct);

    public Task<EmailConfirmation?> FindByTokenHashAsync(string hash, CancellationToken ct = default) =>
        dbContext.EmailConfirmations.FirstOrDefaultAsync(x => x.TokenHash == hash, ct);

    public async Task MarkUsedAsync(Guid confirmationId, CancellationToken ct = default)
    {
        var entity = await dbContext.EmailConfirmations.FirstOrDefaultAsync(x => x.Id == confirmationId, ct);
        entity?.MarkUsed();
    }
}

