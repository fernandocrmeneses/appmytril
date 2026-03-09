using System.ComponentModel.DataAnnotations;
using Mytril.Identity.Api.Validators;

namespace Mytril.Identity.Api.Requests;

public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string TenantId { get; set; } = string.Empty;

    [Required]
    public string TenantProductId { get; set; } = string.Empty;

    [Required]
    [ValidAccessContext]
    public string AccessContext { get; set; } = string.Empty;
}
