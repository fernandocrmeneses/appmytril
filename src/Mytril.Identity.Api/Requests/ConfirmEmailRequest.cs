using System.ComponentModel.DataAnnotations;

namespace Mytril.Identity.Api.Requests;

public sealed class ConfirmEmailRequest
{
    [Required]
    [MinLength(20)]
    public string Token { get; set; } = string.Empty;
}
