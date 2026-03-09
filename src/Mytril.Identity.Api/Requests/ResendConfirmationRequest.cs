using System.ComponentModel.DataAnnotations;

namespace Mytril.Identity.Api.Requests;

public sealed class ResendConfirmationRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}

