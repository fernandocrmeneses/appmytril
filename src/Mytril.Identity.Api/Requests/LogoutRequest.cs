namespace Mytril.Identity.Api.Requests;

public sealed class LogoutRequest
{
    public string RefreshToken { get; set; } = string.Empty;
}

