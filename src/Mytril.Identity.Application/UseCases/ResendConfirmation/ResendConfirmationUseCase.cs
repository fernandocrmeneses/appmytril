using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Repositories;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Application.UseCases.ResendConfirmation;

public sealed class ResendConfirmationUseCase(
    IUserRepository userRepo,
    IEmailConfirmationRepository confirmationRepo,
    ITokenService tokenService
) : IUseCase<ResendConfirmationCommand>
{
    public async Task ExecuteAsync(ResendConfirmationCommand cmd, CancellationToken ct = default)
    {
        var user = await userRepo.FindByEmailAsync(cmd.Email, ct);
        if (user is null || user.EmailConfirmed) return; // silencioso — anti-enumeração

        var rawToken = tokenService.GenerateRefreshToken();
        var tokenHash = tokenService.HashRefreshToken(rawToken);

        var confirmation = EmailConfirmation.Create(user.Id, tokenHash, TimeSpan.FromHours(24));
        await confirmationRepo.AddAsync(confirmation, ct);

        // Email enviado via evento ou serviço externo
    }
}
