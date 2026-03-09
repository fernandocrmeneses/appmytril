using Mytril.Identity.Domain.Exceptions;

namespace Mytril.Identity.Domain.ValueObjects;

public record Email
{
    public string Value { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException("Email cannot be empty.");
        if (!value.Contains('@') || value.Length > 255)
            throw new DomainValidationException("Email format is invalid.");
        Value = value.Trim().ToLowerInvariant();
    }

    public static implicit operator string(Email e) => e.Value;
    public static explicit operator Email(string s) => new(s);
}
