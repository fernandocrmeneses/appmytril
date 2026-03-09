namespace Mytril.Identity.Domain.Exceptions;

public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class DomainValidationException(string message)
    : DomainException("DOMAIN_VALIDATION_ERROR", message);

public sealed class InvalidCredentialsException()
    : DomainException("AUTH_INVALID_CREDENTIALS", "Invalid credentials.");

public sealed class EmailNotConfirmedException()
    : DomainException("AUTH_EMAIL_NOT_CONFIRMED", "Email not confirmed.");

public sealed class UserInactiveException()
    : DomainException("AUTH_USER_INACTIVE", "User is inactive.");

public sealed class UserBlockedException()
    : DomainException("AUTH_USER_BLOCKED", "User is blocked.");

public sealed class NoTenantAccessException()
    : DomainException("AUTH_NO_TENANT_ACCESS", "No tenant access.");

public sealed class NoProductAccessException()
    : DomainException("AUTH_NO_PRODUCT_ACCESS", "No product access.");

public sealed class TokenReuseException()
    : DomainException("AUTH_REFRESH_TOKEN_REVOKED", "Token reuse detected.");
