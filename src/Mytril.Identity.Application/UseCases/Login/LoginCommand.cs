namespace Mytril.Identity.Application.UseCases.Login;

public record LoginCommand(
    string Email,
    string Password,
    string TenantId,
    string TenantProductId,
    string AccessContext,
    string IpAddress,
    string UserAgent
);
