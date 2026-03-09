using System.ComponentModel.DataAnnotations;

namespace Mytril.Identity.Api.Requests;

public sealed class LogoutRequest
{
    [Required]
    [MinLength(20)]
    public string RefreshToken { get; set; } = string.Empty;
}
