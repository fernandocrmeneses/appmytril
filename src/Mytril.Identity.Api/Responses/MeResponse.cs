using Mytril.Identity.Application.UseCases.GetMe;

namespace Mytril.Identity.Api.Responses;

public sealed class MeResponse
{
    public UserResponse User { get; init; } = new();

    public static MeResponse From(GetMeResult result) =>
        new()
        {
            User = new UserResponse
            {
                Id = result.User.Id,
                Name = result.User.Name,
                Email = result.User.Email,
                Status = result.User.Status.ToString(),
                EmailConfirmed = result.User.EmailConfirmed,
                LastLoginAt = result.User.LastLoginAt
            }
        };
}

