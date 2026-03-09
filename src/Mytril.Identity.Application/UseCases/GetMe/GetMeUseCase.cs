using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Application.DTOs;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.Repositories;

namespace Mytril.Identity.Application.UseCases.GetMe;

public sealed class GetMeUseCase(IUserRepository userRepo) : IUseCase<GetMeQuery, GetMeResult>
{
    public async Task<GetMeResult> ExecuteAsync(GetMeQuery query, CancellationToken ct = default)
    {
        var user = await userRepo.FindByIdAsync(query.UserId, ct)
            ?? throw new InvalidCredentialsException();

        return new GetMeResult(UserDto.From(user));
    }
}
