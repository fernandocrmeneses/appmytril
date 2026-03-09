namespace Mytril.Identity.Api.Requests;

public sealed class ResendConfirmationRequest
{
    public string Email { get; set; } = string.Empty;
}

