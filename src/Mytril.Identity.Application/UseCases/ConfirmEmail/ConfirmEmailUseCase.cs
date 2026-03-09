using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.UseCases.ConfirmEmail;

public sealed class ConfirmEmailUseCase(
    IEmailConfirmationRepository confirmationRepo,
    IUserRepository userRepo,
    ITokenService tokenService
) : IUseCase<ConfirmEmailCommand>
{
    public async Task ExecuteAsync(ConfirmEmailCommand cmd, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(cmd.Token);
        var confirmation = await confirmationRepo.FindByTokenHashAsync(hash, ct)
            ?? throw new DomainValidationException("Invalid or expired token.");

        if (!confirmation.IsValid)
            throw new DomainValidationException("Token is expired or already used.");

        var user = await userRepo.FindByIdAsync(confirmation.UserId, ct)
            ?? throw new InvalidCredentialsException();

        user.ConfirmEmail();
        await userRepo.UpdateAsync(user, ct);
        await confirmationRepo.MarkUsedAsync(confirmation.Id, ct);
    }
}
