using Mytril.Identity.Application.Contracts;
using Mytril.Identity.Application.UseCases.ConfirmEmail;
using Mytril.Identity.Application.UseCases.GetMe;
using Mytril.Identity.Application.UseCases.Login;
using Mytril.Identity.Application.UseCases.Logout;
using Mytril.Identity.Application.UseCases.RefreshToken;
using Mytril.Identity.Application.UseCases.ResendConfirmation;

namespace Mytril.Identity.Api.DependencyInjection;

public static class UseCaseExtensions
{
    public static IServiceCollection AddUseCases(this IServiceCollection services)
    {
        services.AddScoped<IUseCase<LoginCommand, LoginResult>, LoginUseCase>();
        services.AddScoped<IUseCase<RefreshTokenCommand, RefreshTokenResult>, RefreshTokenUseCase>();
        services.AddScoped<IUseCase<LogoutCommand>, LogoutUseCase>();
        services.AddScoped<IUseCase<GetMeQuery, GetMeResult>, GetMeUseCase>();
        services.AddScoped<IUseCase<ConfirmEmailCommand>, ConfirmEmailUseCase>();
        services.AddScoped<IUseCase<ResendConfirmationCommand>, ResendConfirmationUseCase>();
        return services;
    }
}

