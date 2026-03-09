namespace Mytril.Identity.Api.Requests;

public sealed class ConfirmEmailRequest
{
    public string Token { get; set; } = string.Empty;
}

