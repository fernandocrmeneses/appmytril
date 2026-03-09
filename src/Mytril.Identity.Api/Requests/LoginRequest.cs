namespace Mytril.Identity.Api.Requests;

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string TenantId { get; set; } = string.Empty;
    public string TenantProductId { get; set; } = string.Empty;
    public string AccessContext { get; set; } = string.Empty;
}

