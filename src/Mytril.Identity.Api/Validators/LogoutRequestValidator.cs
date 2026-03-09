using FluentValidation;
using Mytril.Identity.Api.Requests;

namespace Mytril.Identity.Api.Validators;

public sealed class LogoutRequestValidator : AbstractValidator<LogoutRequest>
{
    public LogoutRequestValidator()
    {
        RuleFor(x => x.RefreshToken).NotEmpty().MinimumLength(20);
    }
}

