using FluentValidation;
using Mytril.Identity.Api.Requests;

namespace Mytril.Identity.Api.Validators;

public sealed class ConfirmEmailRequestValidator : AbstractValidator<ConfirmEmailRequest>
{
    public ConfirmEmailRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MinimumLength(20);
    }
}

