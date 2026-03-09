using FluentValidation;
using Mytril.Identity.Api.Requests;

namespace Mytril.Identity.Api.Validators;

public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.TenantId).NotEmpty().WithMessage("TenantId must be a valid GUID.");
        RuleFor(x => x.TenantProductId).NotEmpty().WithMessage("TenantProductId must be a valid GUID.");
        RuleFor(x => x.AccessContext).NotEmpty().Must(x =>
                x.Equals("portal", StringComparison.OrdinalIgnoreCase)
                || x.Equals("admin", StringComparison.OrdinalIgnoreCase)
                || x.Equals("backoffice", StringComparison.OrdinalIgnoreCase))
            .WithMessage("AccessContext must be one of: portal, admin, backoffice.");
    }
}

