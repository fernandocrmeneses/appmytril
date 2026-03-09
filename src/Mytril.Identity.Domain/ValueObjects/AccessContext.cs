using Mytril.Identity.Domain.Exceptions;

namespace Mytril.Identity.Domain.ValueObjects;

public record AccessContext
{
    private static readonly HashSet<string> Valid = ["portal", "admin", "backoffice"];
    public string Value { get; }

    public AccessContext(string value)
    {
        if (!Valid.Contains(value?.ToLowerInvariant() ?? ""))
            throw new DomainValidationException($"AccessContext '{value}' is invalid.");
        Value = value!.ToLowerInvariant();
    }
}
