using System.ComponentModel.DataAnnotations;

namespace Mytril.Identity.Api.Validators;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidAccessContextAttribute : ValidationAttribute
{
    private static readonly HashSet<string> _valid = ["portal", "admin", "backoffice"];

    public ValidAccessContextAttribute()
        : base("AccessContext must be one of: portal, admin, backoffice.") { }

    public override bool IsValid(object? value) =>
        value is string s && _valid.Contains(s.ToLowerInvariant());
}
