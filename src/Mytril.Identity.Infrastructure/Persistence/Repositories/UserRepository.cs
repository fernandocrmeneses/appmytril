using Microsoft.EntityFrameworkCore;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(IdentityDbContext dbContext) : IUserRepository
{
    public async Task<User?> FindByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await dbContext.Users.FirstOrDefaultAsync(x => x.Email.Value == normalized, ct);
    }

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Users.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task UpdateAsync(User user, CancellationToken ct = default)
    {
        dbContext.Users.Update(user);
        return Task.CompletedTask;
    }
}

