# CLAUDE.md — Mytril Identity Service · API de Login V1.1
> Guia de implementação para o Claude Code.  
> Stack: **.NET 10** · PostgreSQL · Redis · Clean Architecture · DDD · TDD

---

## 1. VISÃO GERAL DO PROJETO

Este é o **Identity Service central** da plataforma Mytril. Responsável por autenticação, autorização RBAC, gestão de sessões com refresh token rotation, soft delete e event grid via Outbox Pattern.

Todos os produtos da plataforma delegam autenticação a este serviço. **Não há regras de negócio de produto aqui** — apenas identidade.

---

## 2. STACK E VERSÕES

| Componente | Tecnologia | Versão |
|---|---|---|
| Runtime | .NET | **10** |
| Framework Web | ASP.NET Core | 10 |
| ORM | Entity Framework Core | 10 |
| Banco Principal | PostgreSQL | 16+ |
| Cache / Rate Limit | Redis (StackExchange.Redis) | 7+ |
| Hash de Senha | Isopoh.Cryptography.Argon2 | latest |
| JWT | System.IdentityModel.Tokens.Jwt | 8+ |
| Testes unitários | xUnit | 2.x |
| Mocks | NSubstitute | 5.x |
| Testes de integração | Microsoft.AspNetCore.Mvc.Testing | 10 |
| Banco em testes | Testcontainers.PostgreSql | 3.x |
| Logging | Serilog (JSON structured) | 4.x |
| Validação | DataAnnotations (nativo .NET) | — |
| Migrations | EF Core Migrations | — |

---

## 3. ESTRUTURA DE PASTAS

```
Mytril.Identity/
│
├── src/
│   ├── Mytril.Identity.Domain/           # Camada de Domínio
│   │   ├── Entities/
│   │   │   ├── User.cs
│   │   │   ├── Session.cs
│   │   │   ├── Tenant.cs
│   │   │   ├── UserTenant.cs
│   │   │   ├── UserTenantProduct.cs
│   │   │   ├── Role.cs
│   │   │   ├── Permission.cs
│   │   │   ├── UserRoleAssignment.cs
│   │   │   └── EmailConfirmation.cs
│   │   ├── ValueObjects/
│   │   │   ├── Email.cs
│   │   │   ├── AccessContext.cs
│   │   │   └── UserStatus.cs
│   │   ├── Enums/
│   │   │   ├── UserStatusEnum.cs
│   │   │   ├── AccessContextEnum.cs
│   │   │   └── OutboxStatusEnum.cs
│   │   ├── Events/
│   │   │   ├── IDomainEvent.cs
│   │   │   ├── TokenRotatedEvent.cs
│   │   │   ├── TokenReuseDetectedEvent.cs
│   │   │   ├── TokenRevokedEvent.cs
│   │   │   └── SessionFamilyRevokedEvent.cs
│   │   ├── Repositories/
│   │   │   ├── IUserRepository.cs
│   │   │   ├── ISessionRepository.cs
│   │   │   ├── ITenantRepository.cs
│   │   │   ├── IUserTenantRepository.cs
│   │   │   ├── IUserTenantProductRepository.cs
│   │   │   ├── IRoleRepository.cs
│   │   │   ├── IPermissionRepository.cs
│   │   │   ├── IClaimRepository.cs
│   │   │   └── IEmailConfirmationRepository.cs
│   │   ├── Services/
│   │   │   ├── IPasswordService.cs
│   │   │   ├── ITokenService.cs
│   │   │   ├── ISessionService.cs
│   │   │   └── IAuthorizationResolver.cs
│   │   ├── Ports/
│   │   │   └── IEventPublisher.cs
│   │   └── Exceptions/
│   │       ├── DomainException.cs
│   │       ├── InvalidCredentialsException.cs
│   │       ├── UserInactiveException.cs
│   │       ├── UserBlockedException.cs
│   │       ├── EmailNotConfirmedException.cs
│   │       ├── NoTenantAccessException.cs
│   │       ├── NoProductAccessException.cs
│   │       └── TokenReuseException.cs
│   │
│   ├── Mytril.Identity.Application/      # Camada de Aplicação
│   │   ├── UseCases/
│   │   │   ├── Login/
│   │   │   │   ├── LoginCommand.cs
│   │   │   │   ├── LoginResult.cs
│   │   │   │   └── LoginUseCase.cs
│   │   │   ├── RefreshToken/
│   │   │   │   ├── RefreshTokenCommand.cs
│   │   │   │   ├── RefreshTokenResult.cs
│   │   │   │   └── RefreshTokenUseCase.cs
│   │   │   ├── Logout/
│   │   │   │   ├── LogoutCommand.cs
│   │   │   │   └── LogoutUseCase.cs
│   │   │   ├── GetMe/
│   │   │   │   ├── GetMeQuery.cs
│   │   │   │   ├── GetMeResult.cs
│   │   │   │   └── GetMeUseCase.cs
│   │   │   ├── ConfirmEmail/
│   │   │   │   ├── ConfirmEmailCommand.cs
│   │   │   │   └── ConfirmEmailUseCase.cs
│   │   │   └── ResendConfirmation/
│   │   │       ├── ResendConfirmationCommand.cs
│   │   │       └── ResendConfirmationUseCase.cs
│   │   ├── DTOs/
│   │   │   ├── AuthContextDto.cs
│   │   │   ├── UserDto.cs
│   │   │   └── TokenPairDto.cs
│   │   └── Contracts/
│   │       └── IUseCase.cs
│   │
│   ├── Mytril.Identity.Infrastructure/   # Camada de Infraestrutura
│   │   ├── Persistence/
│   │   │   ├── IdentityDbContext.cs
│   │   │   ├── Configurations/           # IEntityTypeConfiguration<T>
│   │   │   │   ├── UserConfiguration.cs
│   │   │   │   ├── SessionConfiguration.cs
│   │   │   │   └── ... (uma por entidade)
│   │   │   ├── Repositories/
│   │   │   │   ├── UserRepository.cs
│   │   │   │   ├── SessionRepository.cs
│   │   │   │   └── ... (uma por interface)
│   │   │   └── Migrations/
│   │   ├── Security/
│   │   │   ├── Argon2PasswordService.cs
│   │   │   └── JwtTokenProvider.cs
│   │   ├── Cache/
│   │   │   └── RedisRateLimitService.cs
│   │   ├── Messaging/
│   │   │   ├── OutboxEventBus.cs
│   │   │   └── OutboxDispatcher.cs       # Hosted Service
│   │   ├── Email/
│   │   │   └── SmtpEmailProvider.cs
│   │   ├── Audit/
│   │   │   └── PostgresAuditLogger.cs
│   │   └── DependencyInjection/
│   │       └── InfrastructureExtensions.cs
│   │
│   └── Mytril.Identity.Api/              # Camada de Apresentação
│       ├── Controllers/
│       │   └── AuthController.cs
│       ├── Middlewares/
│       │   ├── ExceptionHandlerMiddleware.cs
│       │   └── CorrelationIdMiddleware.cs
│       ├── Filters/
│       │   └── ValidationFilter.cs
│       ├── Requests/
│       │   ├── LoginRequest.cs
│       │   ├── RefreshTokenRequest.cs
│       │   ├── LogoutRequest.cs
│       │   └── ConfirmEmailRequest.cs
│       ├── Responses/
│       │   ├── LoginResponse.cs
│       │   ├── ErrorResponse.cs
│       │   └── MeResponse.cs
│       ├── Validators/                   # DataAnnotations customizados
│       │   └── ValidAccessContextAttribute.cs
│       ├── DependencyInjection/
│       │   └── ApiExtensions.cs
│       └── Program.cs
│
└── tests/
    ├── Mytril.Identity.Domain.Tests/
    │   ├── Entities/
    │   ├── ValueObjects/
    │   └── Services/
    ├── Mytril.Identity.Application.Tests/
    │   ├── UseCases/
    │   │   ├── Login/
    │   │   ├── RefreshToken/
    │   │   ├── Logout/
    │   │   └── GetMe/
    │   └── Fixtures/
    └── Mytril.Identity.Integration.Tests/
        ├── Auth/
        │   ├── LoginEndpointTests.cs
        │   ├── RefreshTokenEndpointTests.cs
        │   └── LogoutEndpointTests.cs
        └── Fixtures/
            └── IdentityWebApplicationFactory.cs
```

---

## 4. REGRAS DE ARQUITETURA — OBRIGATÓRIAS

### 4.1 Dependências entre projetos

```
Api        → Application, Infrastructure
Application → Domain
Infrastructure → Domain
Domain      → (nenhum projeto interno)
```

**Violações proibidas:**
- `Domain` **nunca** referencia `Application`, `Infrastructure` ou `Api`.
- `Application` **nunca** referencia `Infrastructure` ou `Api`.
- Nenhuma camada importa namespace da camada superior.

### 4.2 Clean Architecture — o que fica em cada camada

| Camada | Permitido | Proibido |
|--------|-----------|---------|
| **Domain** | Entidades, Value Objects, Enums, Interfaces de repositório, Interfaces de serviço, Domain Events, Exceções de domínio | EF Core, HttpClient, Redis, qualquer biblioteca externa |
| **Application** | Use Cases, Commands/Queries, DTOs, mapeamentos, IUseCase | EF Core, Redis, ASP.NET, acesso direto ao banco |
| **Infrastructure** | Implementações concretas, DbContext, migrations, providers | Regras de negócio, lógica de domínio |
| **Api** | Controllers, Requests, Responses, Middlewares, DataAnnotations, DI wiring | Lógica de negócio, acesso direto ao banco |

### 4.3 DDD — regras de modelagem

- Entidades **sempre** têm `Id` privado com setter; criação somente via factory method ou construtor.
- Entidades **nunca** expõem setters públicos — mutations somente via métodos de domínio.
- Value Objects são `record` imutáveis com validação no construtor.
- Domain Events são `record` imutáveis com `OccurredAt = DateTime.UtcNow`.
- Cada Aggregate Root controla seus invariantes internamente.
- **User** é Aggregate Root. Acesso a `Session`, `UserTenant`, `UserTenantProduct`, `UserRoleAssignment` somente via repositório próprio.

**Exemplo de entidade correta:**
```csharp
// ✅ CORRETO
public class User : AggregateRoot
{
    public Guid Id { get; private set; }
    public Email Email { get; private set; }
    public UserStatusEnum Status { get; private set; }
    public DateTime? DeletedAt { get; private set; }

    private User() { } // EF Core

    public static User Create(Email email, string passwordHash) =>
        new() { Id = Guid.NewGuid(), Email = email, PasswordHash = passwordHash,
                Status = UserStatusEnum.PendingConfirmation };

    public void Activate() { /* valida invariante + muda status */ }
    public void SoftDelete(Guid deletedBy) { /* valida + seta DeletedAt */ }
}

// ❌ ERRADO
public class User
{
    public string Email { get; set; }        // setter público
    public string Status { get; set; }       // string primitiva, sem Value Object
    public UserRepository Repo { get; set; } // dependência de infra
}
```

### 4.4 TDD — fluxo obrigatório

**Para cada Use Case, siga nesta ordem:**
1. Escreva o teste que falha (`Red`).
2. Escreva o mínimo de código para passar (`Green`).
3. Refatore mantendo os testes verdes (`Refactor`).

**Para cada método de repositório ou serviço:**
1. Escreva o teste de unidade com mock/stub antes da implementação.
2. Escreva o teste de integração com Testcontainers após a implementação.

**Cobertura mínima esperada:**
- Domain: 100%
- Application (Use Cases): 100%
- Infrastructure: 80% (integração)
- Api: 70% (integração de endpoint)

---

## 5. DOMÍNIO — IMPLEMENTAÇÃO DETALHADA

### 5.1 Value Objects

```csharp
// src/Mytril.Identity.Domain/ValueObjects/Email.cs
public record Email
{
    public string Value { get; }

    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Email cannot be empty.");
        if (!value.Contains('@') || value.Length > 255)
            throw new DomainException("Email format is invalid.");
        Value = value.Trim().ToLowerInvariant();
    }

    public static implicit operator string(Email e) => e.Value;
    public static explicit operator Email(string s) => new(s);
}

// src/Mytril.Identity.Domain/ValueObjects/AccessContext.cs
public record AccessContext
{
    private static readonly HashSet<string> Valid = ["portal", "admin", "backoffice"];
    public string Value { get; }

    public AccessContext(string value)
    {
        if (!Valid.Contains(value?.ToLowerInvariant() ?? ""))
            throw new DomainException($"AccessContext '{value}' is invalid.");
        Value = value!.ToLowerInvariant();
    }
}
```

### 5.2 Base de Entidade

```csharp
// src/Mytril.Identity.Domain/Entities/AggregateRoot.cs
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void AddDomainEvent(IDomainEvent @event) =>
        _domainEvents.Add(@event);

    public void ClearDomainEvents() => _domainEvents.Clear();
}

// src/Mytril.Identity.Domain/Entities/SoftDeletableEntity.cs
public abstract class SoftDeletableEntity
{
    public DateTime? DeletedAt { get; private set; }
    public Guid? DeletedBy { get; private set; }
    public bool IsDeleted => DeletedAt.HasValue;

    protected void MarkDeleted(Guid deletedBy)
    {
        DeletedAt = DateTime.UtcNow;
        DeletedBy = deletedBy;
    }

    protected void Restore()
    {
        DeletedAt = null;
        DeletedBy = null;
    }
}
```

### 5.3 Entidade User

```csharp
// src/Mytril.Identity.Domain/Entities/User.cs
public class User : AggregateRoot, SoftDeletableEntity
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = default!;
    public Email Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public UserStatusEnum Status { get; private set; }
    public bool EmailConfirmed { get; private set; }
    public DateTime? LastLoginAt { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private User() { } // EF Core

    public static User Create(string name, Email email, string passwordHash)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Email = email,
            PasswordHash = passwordHash,
            Status = UserStatusEnum.PendingConfirmation,
            EmailConfirmed = false,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }

    public void ConfirmEmail()
    {
        if (IsDeleted) throw new DomainException("User is deleted.");
        EmailConfirmed = true;
        Status = UserStatusEnum.Active;
        UpdatedAt = DateTime.UtcNow;
    }

    public void RecordLogin()
    {
        LastLoginAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void SoftDelete(Guid deletedBy)
    {
        if (IsDeleted) return;
        MarkDeleted(deletedBy);
        AddDomainEvent(new EntitySoftDeletedEvent(nameof(User), Id, deletedBy));
        UpdatedAt = DateTime.UtcNow;
    }

    // Validações de acesso — usadas pelo LoginUseCase
    public void EnsureCanAuthenticate()
    {
        if (IsDeleted)
            throw new InvalidCredentialsException();
        if (!EmailConfirmed)
            throw new EmailNotConfirmedException();
        if (Status == UserStatusEnum.Inactive)
            throw new UserInactiveException();
        if (Status == UserStatusEnum.Blocked)
            throw new UserBlockedException();
    }
}
```

### 5.4 Entidade Session

```csharp
// src/Mytril.Identity.Domain/Entities/Session.cs
public class Session : SoftDeletableEntity
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid TenantId { get; private set; }
    public Guid TenantProductId { get; private set; }
    public AccessContext AccessContext { get; private set; } = default!;
    public string RefreshTokenHash { get; private set; } = default!;
    public string IpAddress { get; private set; } = default!;
    public string UserAgent { get; private set; } = default!;
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Session() { }

    public static Session Create(
        Guid userId, Guid tenantId, Guid tenantProductId,
        AccessContext context, string refreshTokenHash,
        string ipAddress, string userAgent, TimeSpan ttl) =>
        new()
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TenantId = tenantId,
            TenantProductId = tenantProductId,
            AccessContext = context,
            RefreshTokenHash = refreshTokenHash,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            ExpiresAt = DateTime.UtcNow.Add(ttl),
            CreatedAt = DateTime.UtcNow
        };

    public bool IsActive => RevokedAt == null && !IsDeleted && ExpiresAt > DateTime.UtcNow;

    public void Revoke()
    {
        if (RevokedAt.HasValue) return;
        RevokedAt = DateTime.UtcNow;
    }
}
```

### 5.5 Interfaces de Repositório

```csharp
// src/Mytril.Identity.Domain/Repositories/IUserRepository.cs
public interface IUserRepository
{
    Task<User?> FindByEmailAsync(string email, CancellationToken ct = default);
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default);
    Task UpdateAsync(User user, CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/ISessionRepository.cs
public interface ISessionRepository
{
    Task AddAsync(Session session, CancellationToken ct = default);
    Task<Session?> FindByRefreshTokenHashAsync(string hash, CancellationToken ct = default);
    Task UpdateAsync(Session session, CancellationToken ct = default);
    Task RevokeAllByUserAsync(Guid userId, CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/IUserTenantRepository.cs
public interface IUserTenantRepository
{
    Task<UserTenant?> FindActiveAsync(Guid userId, Guid tenantId, CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/IUserTenantProductRepository.cs
public interface IUserTenantProductRepository
{
    Task<UserTenantProduct?> FindActiveAsync(
        Guid userId, Guid tenantProductId, string accessContext,
        CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/IRoleRepository.cs
public interface IRoleRepository
{
    Task<IReadOnlyList<Role>> FindByAssignmentAsync(
        Guid userId, Guid tenantProductId, string accessContext,
        CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/IPermissionRepository.cs
public interface IPermissionRepository
{
    Task<IReadOnlyList<Permission>> FindByRolesAsync(
        IEnumerable<Guid> roleIds, CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Repositories/IEmailConfirmationRepository.cs
public interface IEmailConfirmationRepository
{
    Task AddAsync(EmailConfirmation confirmation, CancellationToken ct = default);
    Task<EmailConfirmation?> FindByTokenHashAsync(string hash, CancellationToken ct = default);
    Task MarkUsedAsync(Guid confirmationId, CancellationToken ct = default);
}
```

### 5.6 Interfaces de Serviço de Domínio

```csharp
// src/Mytril.Identity.Domain/Services/IPasswordService.cs
public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

// src/Mytril.Identity.Domain/Services/ITokenService.cs
public interface ITokenService
{
    string GenerateAccessToken(AuthorizationContext context);
    string GenerateRefreshToken();        // 256-bit raw
    string HashRefreshToken(string raw);  // SHA-256
    ClaimsPrincipal? ValidateAccessToken(string token);
}

// src/Mytril.Identity.Domain/Services/IAuthorizationResolver.cs
public interface IAuthorizationResolver
{
    Task<AuthorizationContext> ResolveAsync(
        Guid userId, Guid tenantId, Guid tenantProductId,
        string accessContext, CancellationToken ct = default);
}

// src/Mytril.Identity.Domain/Services/ISessionService.cs
public interface ISessionService
{
    Task<Session> CreateSessionAsync(
        Guid userId, AuthorizationContext context,
        string refreshTokenHash, string ip, string userAgent,
        CancellationToken ct = default);
}
```

### 5.7 Port — IEventPublisher

```csharp
// src/Mytril.Identity.Domain/Ports/IEventPublisher.cs
public interface IEventPublisher
{
    Task PublishAsync(IDomainEvent @event, CancellationToken ct = default);
}
```

### 5.8 Domain Events

```csharp
// src/Mytril.Identity.Domain/Events/IDomainEvent.cs
public interface IDomainEvent
{
    Guid EventId { get; }
    string EventType { get; }
    DateTime OccurredAt { get; }
    string TraceId { get; }
}

// src/Mytril.Identity.Domain/Events/TokenRotatedEvent.cs
public record TokenRotatedEvent(
    Guid UserId,
    Guid TenantId,
    Guid TenantProductId,
    string AccessContext,
    Guid OldSessionId,
    Guid NewSessionId,
    string IpAddress,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "TOKEN_ROTATED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}

// src/Mytril.Identity.Domain/Events/TokenReuseDetectedEvent.cs
public record TokenReuseDetectedEvent(
    Guid UserId,
    Guid SessionId,
    string IpAddress,
    string TraceId
) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
    public string EventType => "TOKEN_REUSE_DETECTED";
    public DateTime OccurredAt { get; } = DateTime.UtcNow;
}
```

### 5.9 Exceções de Domínio

```csharp
// src/Mytril.Identity.Domain/Exceptions/DomainException.cs
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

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
```

---

## 6. APLICAÇÃO — USE CASES

### 6.1 Contrato base

```csharp
// src/Mytril.Identity.Application/Contracts/IUseCase.cs
public interface IUseCase<TCommand, TResult>
{
    Task<TResult> ExecuteAsync(TCommand command, CancellationToken ct = default);
}

public interface IUseCase<TCommand>
{
    Task ExecuteAsync(TCommand command, CancellationToken ct = default);
}
```

### 6.2 LoginUseCase — implementação completa

```csharp
// src/Mytril.Identity.Application/UseCases/Login/LoginCommand.cs
public record LoginCommand(
    string Email,
    string Password,
    string TenantId,
    string TenantProductId,
    string AccessContext,
    string IpAddress,
    string UserAgent
);

// src/Mytril.Identity.Application/UseCases/Login/LoginResult.cs
public record LoginResult(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    string TokenType,
    UserDto User,
    AuthContextDto Context
);

// src/Mytril.Identity.Application/UseCases/Login/LoginUseCase.cs
public sealed class LoginUseCase(
    IUserRepository userRepo,
    IUserTenantRepository userTenantRepo,
    IUserTenantProductRepository userTenantProductRepo,
    IPasswordService passwordService,
    IAuthorizationResolver authResolver,
    ITokenService tokenService,
    ISessionRepository sessionRepo,
    IEventPublisher eventPublisher
) : IUseCase<LoginCommand, LoginResult>
{
    public async Task<LoginResult> ExecuteAsync(LoginCommand cmd, CancellationToken ct = default)
    {
        // 1. Localizar usuário (sempre genérico em caso de não encontrar)
        var user = await userRepo.FindByEmailAsync(cmd.Email, ct)
            ?? throw new InvalidCredentialsException();

        // 2. Verificar se pode autenticar (lógica no próprio User)
        user.EnsureCanAuthenticate();

        // 3. Verificar senha
        if (!passwordService.Verify(cmd.Password, user.PasswordHash))
            throw new InvalidCredentialsException();

        var tenantId = Guid.Parse(cmd.TenantId);
        var tenantProductId = Guid.Parse(cmd.TenantProductId);

        // 4. Verificar vínculo com tenant
        var userTenant = await userTenantRepo.FindActiveAsync(user.Id, tenantId, ct)
            ?? throw new NoTenantAccessException();

        // 5. Verificar vínculo com produto/contexto
        var userTenantProduct = await userTenantProductRepo.FindActiveAsync(
            user.Id, tenantProductId, cmd.AccessContext, ct)
            ?? throw new NoProductAccessException();

        // 6. Resolver autorização
        var authContext = await authResolver.ResolveAsync(
            user.Id, tenantId, tenantProductId, cmd.AccessContext, ct);

        // 7. Gerar tokens
        var accessToken = tokenService.GenerateAccessToken(authContext);
        var rawRefreshToken = tokenService.GenerateRefreshToken();
        var refreshTokenHash = tokenService.HashRefreshToken(rawRefreshToken);

        // 8. Persistir sessão
        var session = Session.Create(
            user.Id, tenantId, tenantProductId,
            new AccessContext(cmd.AccessContext),
            refreshTokenHash, cmd.IpAddress, cmd.UserAgent,
            TimeSpan.FromMinutes(15));
        await sessionRepo.AddAsync(session, ct);

        // 9. Atualizar último login
        user.RecordLogin();
        await userRepo.UpdateAsync(user, ct);

        // 10. Publicar evento (assíncrono via Outbox)
        await eventPublisher.PublishAsync(new AuthLoginSuccessEvent(
            user.Id, tenantId, tenantProductId, cmd.AccessContext, cmd.IpAddress,
            traceId: Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);

        return new LoginResult(
            AccessToken: accessToken,
            RefreshToken: rawRefreshToken,
            ExpiresIn: 900,
            TokenType: "Bearer",
            User: UserDto.From(user),
            Context: AuthContextDto.From(authContext));
    }
}
```

### 6.3 RefreshTokenUseCase

```csharp
// src/Mytril.Identity.Application/UseCases/RefreshToken/RefreshTokenUseCase.cs
public sealed class RefreshTokenUseCase(
    ISessionRepository sessionRepo,
    IUserRepository userRepo,
    IAuthorizationResolver authResolver,
    ITokenService tokenService,
    IEventPublisher eventPublisher
) : IUseCase<RefreshTokenCommand, RefreshTokenResult>
{
    public async Task<RefreshTokenResult> ExecuteAsync(
        RefreshTokenCommand cmd, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(cmd.RefreshToken);

        // 1. Localizar sessão pelo hash
        var session = await sessionRepo.FindByRefreshTokenHashAsync(hash, ct);

        // 2. Detectar reuso — token já revogado
        if (session is not null && !session.IsActive)
        {
            await sessionRepo.RevokeAllByUserAsync(session.UserId, ct);
            await eventPublisher.PublishAsync(new TokenReuseDetectedEvent(
                session.UserId, session.Id, cmd.IpAddress,
                Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);
            throw new TokenReuseException();
        }

        if (session is null || !session.IsActive)
            throw new InvalidCredentialsException();

        // 3. Verificar usuário ainda pode autenticar
        var user = await userRepo.FindByIdAsync(session.UserId, ct)
            ?? throw new InvalidCredentialsException();
        user.EnsureCanAuthenticate();

        // 4. Re-resolver autorização
        var authContext = await authResolver.ResolveAsync(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext.Value, ct);

        // 5. Gerar novos tokens
        var newAccessToken = tokenService.GenerateAccessToken(authContext);
        var newRawRefresh = tokenService.GenerateRefreshToken();
        var newHash = tokenService.HashRefreshToken(newRawRefresh);

        // 6. Revogar sessão antiga e criar nova
        var oldSessionId = session.Id;
        session.Revoke();
        await sessionRepo.UpdateAsync(session, ct);

        var newSession = Session.Create(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext, newHash, cmd.IpAddress, cmd.UserAgent,
            TimeSpan.FromMinutes(15));
        await sessionRepo.AddAsync(newSession, ct);

        // 7. Publicar evento de rotação
        await eventPublisher.PublishAsync(new TokenRotatedEvent(
            session.UserId, session.TenantId, session.TenantProductId,
            session.AccessContext.Value, oldSessionId, newSession.Id,
            cmd.IpAddress, Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);

        return new RefreshTokenResult(newAccessToken, newRawRefresh, 900, "Bearer");
    }
}
```

### 6.4 LogoutUseCase

```csharp
public sealed class LogoutUseCase(
    ISessionRepository sessionRepo,
    ITokenService tokenService,
    IEventPublisher eventPublisher
) : IUseCase<LogoutCommand>
{
    public async Task ExecuteAsync(LogoutCommand cmd, CancellationToken ct = default)
    {
        var hash = tokenService.HashRefreshToken(cmd.RefreshToken);
        var session = await sessionRepo.FindByRefreshTokenHashAsync(hash, ct);

        if (session is null || !session.IsActive) return; // idempotente

        session.Revoke();
        await sessionRepo.UpdateAsync(session, ct);

        await eventPublisher.PublishAsync(new TokenRevokedEvent(
            session.UserId, session.Id, "logout",
            Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString()), ct);
    }
}
```

---

## 7. INFRAESTRUTURA — IMPLEMENTAÇÃO

### 7.1 DbContext

```csharp
// src/Mytril.Identity.Infrastructure/Persistence/IdentityDbContext.cs
public class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<UserTenant> UserTenants => Set<UserTenant>();
    public DbSet<UserTenantProduct> UserTenantProducts => Set<UserTenantProduct>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<EmailConfirmation> EmailConfirmations => Set<EmailConfirmation>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        base.OnModelCreating(builder);
    }
}
```

### 7.2 Filtro Global de Soft Delete

```csharp
// src/Mytril.Identity.Infrastructure/Persistence/Configurations/UserConfiguration.cs
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.HasIndex(u => u.Email).IsUnique();

        // Soft Delete — filtro global automático
        builder.HasQueryFilter(u => u.DeletedAt == null);

        builder.OwnsOne(u => u.Email, e => {
            e.Property(v => v.Value).HasColumnName("email").HasMaxLength(255).IsRequired();
        });
        builder.OwnsOne(u => u.AccessContext, a => {
            a.Property(v => v.Value).HasColumnName("access_context");
        });

        builder.Property(u => u.Status)
               .HasConversion<string>()
               .HasMaxLength(50);

        builder.ToTable("users");
    }
}
```

### 7.3 UserRepository

```csharp
// src/Mytril.Identity.Infrastructure/Persistence/Repositories/UserRepository.cs
public sealed class UserRepository(IdentityDbContext db) : IUserRepository
{
    // HasQueryFilter automático aplica deletedAt IS NULL
    public Task<User?> FindByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email.Value == email.ToLowerInvariant(), ct);

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task UpdateAsync(User user, CancellationToken ct = default)
    {
        db.Users.Update(user);
        return db.SaveChangesAsync(ct);
    }
}
```

### 7.4 Argon2PasswordService

```csharp
// src/Mytril.Identity.Infrastructure/Security/Argon2PasswordService.cs
public sealed class Argon2PasswordService : IPasswordService
{
    // Argon2id: memória ≥ 64MB, iterações ≥ 3, threads ≥ 4
    private static readonly Argon2Config Config = new()
    {
        Type = Argon2Type.DataIndependentAddressing,
        Version = Argon2Version.Nineteen,
        MemoryCost = 65536,   // 64MB
        TimeCost = 3,
        Lanes = 4,
        Threads = 4,
        HashLength = 32
    };

    public string Hash(string password)
    {
        var config = Config with { Password = Encoding.UTF8.GetBytes(password) };
        using var hasher = new Argon2(config);
        return hasher.Hash().EncodedString;
    }

    public bool Verify(string password, string hash)
    {
        return Argon2.Verify(hash, password);
    }
}
```

### 7.5 JwtTokenProvider

```csharp
// src/Mytril.Identity.Infrastructure/Security/JwtTokenProvider.cs
public sealed class JwtTokenProvider(IOptions<JwtOptions> opts) : ITokenService
{
    private readonly JwtOptions _opts = opts.Value;

    public string GenerateAccessToken(AuthorizationContext context)
    {
        var key = new RsaSecurityKey(RSA.Create().ImportRSAPrivateKey(
            Convert.FromBase64String(_opts.PrivateKeyBase64), out _));
        var creds = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, context.UserId.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new("tenantId", context.TenantId.ToString()),
            new("tenantSlug", context.TenantSlug),
            new("tenantProductId", context.TenantProductId.ToString()),
            new("accessContext", context.AccessContext),
        };
        claims.AddRange(context.Roles.Select(r => new Claim("roles", r)));
        claims.AddRange(context.Permissions.Select(p => new Claim("permissions", p)));

        var token = new JwtSecurityToken(
            issuer: "mytril-identity",
            audience: context.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(15),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32); // 256-bit
        return Convert.ToBase64String(bytes);
    }

    public string HashRefreshToken(string raw)
    {
        var bytes = SHA256.HashData(Convert.FromBase64String(raw));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    public ClaimsPrincipal? ValidateAccessToken(string token)
    {
        // implementação com TokenValidationParameters
        throw new NotImplementedException();
    }
}
```

### 7.6 OutboxEventBus

```csharp
// src/Mytril.Identity.Infrastructure/Messaging/OutboxEventBus.cs
public sealed class OutboxEventBus(IdentityDbContext db) : IEventPublisher
{
    public async Task PublishAsync(IDomainEvent @event, CancellationToken ct = default)
    {
        var message = new OutboxMessage
        {
            Id = Guid.NewGuid(),
            EventId = @event.EventId,
            EventType = @event.EventType,
            EventVersion = "1.0",
            Source = "mytril-identity",
            Payload = JsonSerializer.Serialize(@event, @event.GetType()),
            Status = OutboxStatusEnum.Pending,
            CreatedAt = DateTime.UtcNow,
            RetryCount = 0,
            MaxRetries = 3
        };
        await db.OutboxMessages.AddAsync(message, ct);
        // Não chama SaveChanges aqui — atomicidade garantida pelo use case
    }
}
```

### 7.7 OutboxDispatcher (Hosted Service)

```csharp
// src/Mytril.Identity.Infrastructure/Messaging/OutboxDispatcher.cs
public sealed class OutboxDispatcher(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxDispatcher> logger
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await ProcessPendingAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ProcessPendingAsync(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();

        var messages = await db.OutboxMessages
            .Where(m => m.Status == OutboxStatusEnum.Pending && m.RetryCount < m.MaxRetries)
            .OrderBy(m => m.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        foreach (var msg in messages)
        {
            try
            {
                msg.Status = OutboxStatusEnum.Processing;
                await db.SaveChangesAsync(ct);

                // Dispatch para subscribers registrados
                var handlers = scope.ServiceProvider
                    .GetKeyedServices<IOutboxEventHandler>(msg.EventType);
                foreach (var h in handlers)
                    await h.HandleAsync(msg, ct);

                msg.Status = OutboxStatusEnum.Processed;
                msg.ProcessedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                msg.RetryCount++;
                msg.Status = msg.RetryCount >= msg.MaxRetries
                    ? OutboxStatusEnum.Failed
                    : OutboxStatusEnum.Pending;
                msg.ErrorMessage = ex.Message;
                logger.LogError(ex, "Failed to process outbox message {EventId}", msg.EventId);
            }
            finally
            {
                await db.SaveChangesAsync(ct);
            }
        }
    }
}
```

---

## 8. API — CAMADA DE APRESENTAÇÃO

### 8.1 AuthController

```csharp
// src/Mytril.Identity.Api/Controllers/AuthController.cs
[ApiController]
[Route("api/v1/auth")]
[Produces("application/json")]
public sealed class AuthController(
    IUseCase<LoginCommand, LoginResult> loginUseCase,
    IUseCase<RefreshTokenCommand, RefreshTokenResult> refreshUseCase,
    IUseCase<LogoutCommand> logoutUseCase,
    IUseCase<GetMeQuery, GetMeResult> getMeUseCase,
    IUseCase<ConfirmEmailCommand> confirmEmailUseCase
) : ControllerBase
{
    [HttpPost("login")]
    [ProducesResponseType<LoginResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest req, CancellationToken ct)
    {
        var cmd = new LoginCommand(
            req.Email, req.Password, req.TenantId, req.TenantProductId,
            req.AccessContext, GetClientIp(), GetUserAgent());

        var result = await loginUseCase.ExecuteAsync(cmd, ct);
        return Ok(LoginResponse.From(result));
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequest req, CancellationToken ct)
    {
        var cmd = new RefreshTokenCommand(req.RefreshToken, GetClientIp(), GetUserAgent());
        var result = await refreshUseCase.ExecuteAsync(cmd, ct);
        return Ok(result);
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest req, CancellationToken ct)
    {
        await logoutUseCase.ExecuteAsync(new LogoutCommand(req.RefreshToken), ct);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var userId = Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);
        var result = await getMeUseCase.ExecuteAsync(new GetMeQuery(userId), ct);
        return Ok(result);
    }

    [HttpPost("email/confirm")]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest req, CancellationToken ct)
    {
        await confirmEmailUseCase.ExecuteAsync(new ConfirmEmailCommand(req.Token), ct);
        return NoContent();
    }

    private string GetClientIp() =>
        HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    private string GetUserAgent() =>
        Request.Headers.UserAgent.ToString();
}
```

### 8.2 Validação — DataAnnotations

A validação de entrada usa **DataAnnotations nativo do .NET** (sem FluentValidation). O atributo `[ApiController]` retorna automaticamente `400 Bad Request` com os erros de validação.

**Atributos padrão utilizados:**
- `[Required]` — campo obrigatório
- `[EmailAddress]` — formato de e-mail
- `[MinLength(n)]` — comprimento mínimo

**Atributo customizado para AccessContext:**
```csharp
// src/Mytril.Identity.Api/Validators/ValidAccessContextAttribute.cs
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class ValidAccessContextAttribute : ValidationAttribute
{
    private static readonly HashSet<string> _valid = ["portal", "admin", "backoffice"];

    public ValidAccessContextAttribute()
        : base("AccessContext must be one of: portal, admin, backoffice.") { }

    public override bool IsValid(object? value) =>
        value is string s && _valid.Contains(s.ToLowerInvariant());
}
```

**Exemplo de Request:**
```csharp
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
```

### 8.3 ExceptionHandlerMiddleware

```csharp
// src/Mytril.Identity.Api/Middlewares/ExceptionHandlerMiddleware.cs
public sealed class ExceptionHandlerMiddleware(RequestDelegate next, ILogger<ExceptionHandlerMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (DomainException ex)
        {
            logger.LogWarning("Domain exception: {Code} {Message}", ex.Code, ex.Message);
            ctx.Response.StatusCode = MapStatusCode(ex);
            ctx.Response.ContentType = "application/json";
            await ctx.Response.WriteAsJsonAsync(new ErrorResponse(
                Code: ex.Code,
                Message: ex.Message,
                TraceId: Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier,
                Timestamp: DateTime.UtcNow));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception");
            ctx.Response.StatusCode = 500;
            await ctx.Response.WriteAsJsonAsync(new ErrorResponse(
                "INTERNAL_ERROR", "An unexpected error occurred.",
                Activity.Current?.TraceId.ToString() ?? ctx.TraceIdentifier,
                DateTime.UtcNow));
        }
    }

    private static int MapStatusCode(DomainException ex) => ex.Code switch
    {
        "AUTH_INVALID_CREDENTIALS" => 401,
        "AUTH_EMAIL_NOT_CONFIRMED" => 401,
        "AUTH_USER_INACTIVE"       => 401,
        "AUTH_USER_BLOCKED"        => 401,
        "AUTH_NO_TENANT_ACCESS"    => 401,
        "AUTH_NO_PRODUCT_ACCESS"   => 401,
        "AUTH_REFRESH_TOKEN_REVOKED" => 401,
        "AUTH_TOO_MANY_ATTEMPTS"   => 429,
        _ => 400
    };
}
```

### 8.3 Program.cs

```csharp
// src/Mytril.Identity.Api/Program.cs
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddInfrastructure(builder.Configuration)
    .AddApplication()
    .AddApiServices();

builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.WithProperty("Service", "mytril-identity")
       .WriteTo.Console(new CompactJsonFormatter()));

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlerMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.UseHttpsRedirection();

app.Run();
```

---

## 9. TESTES — PADRÕES E EXEMPLOS

### 9.1 Nomenclatura de testes

```
<Método>_<Cenário>_<ResultadoEsperado>
```

Exemplos:
- `ExecuteAsync_WithValidCredentials_ReturnsTokenPair`
- `ExecuteAsync_WithInactiveUser_ThrowsUserInactiveException`
- `EnsureCanAuthenticate_WhenUserIsDeleted_ThrowsInvalidCredentials`

### 9.2 Testes de Domínio

```csharp
// tests/Mytril.Identity.Domain.Tests/Entities/UserTests.cs
public class UserTests
{
    [Fact]
    public void Create_WithValidData_SetsStatusAsPendingConfirmation()
    {
        var user = User.Create("Fernando Meneses", new Email("user@test.com"), "hash");

        Assert.Equal(UserStatusEnum.PendingConfirmation, user.Status);
        Assert.False(user.EmailConfirmed);
    }

    [Fact]
    public void EnsureCanAuthenticate_WhenEmailNotConfirmed_ThrowsEmailNotConfirmedException()
    {
        var user = User.Create("Test", new Email("test@test.com"), "hash");

        Assert.Throws<EmailNotConfirmedException>(() => user.EnsureCanAuthenticate());
    }

    [Fact]
    public void EnsureCanAuthenticate_WhenUserIsDeleted_ThrowsInvalidCredentialsException()
    {
        var user = User.Create("Test", new Email("test@test.com"), "hash");
        user.ConfirmEmail();
        user.SoftDelete(Guid.NewGuid());

        Assert.Throws<InvalidCredentialsException>(() => user.EnsureCanAuthenticate());
    }

    [Fact]
    public void SoftDelete_AddsEntitySoftDeletedDomainEvent()
    {
        var user = User.Create("Test", new Email("t@t.com"), "h");
        var actorId = Guid.NewGuid();

        user.SoftDelete(actorId);

        Assert.Single(user.DomainEvents);
        Assert.IsType<EntitySoftDeletedEvent>(user.DomainEvents[0]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("notanemail")]
    [InlineData("@domain.com")]
    public void Email_WithInvalidValue_ThrowsDomainException(string invalid)
    {
        Assert.Throws<DomainException>(() => new Email(invalid));
    }
}
```

### 9.3 Testes de Use Case (Application)

```csharp
// tests/Mytril.Identity.Application.Tests/UseCases/Login/LoginUseCaseTests.cs
public class LoginUseCaseTests
{
    private readonly IUserRepository _userRepo = Substitute.For<IUserRepository>();
    private readonly IUserTenantRepository _userTenantRepo = Substitute.For<IUserTenantRepository>();
    private readonly IUserTenantProductRepository _userTenantProductRepo = Substitute.For<IUserTenantProductRepository>();
    private readonly IPasswordService _passwordService = Substitute.For<IPasswordService>();
    private readonly IAuthorizationResolver _authResolver = Substitute.For<IAuthorizationResolver>();
    private readonly ITokenService _tokenService = Substitute.For<ITokenService>();
    private readonly ISessionRepository _sessionRepo = Substitute.For<ISessionRepository>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private LoginUseCase CreateSut() => new(
        _userRepo, _userTenantRepo, _userTenantProductRepo,
        _passwordService, _authResolver, _tokenService,
        _sessionRepo, _eventPublisher);

    private static LoginCommand ValidCommand => new(
        "user@test.com", "Senha@123",
        Guid.NewGuid().ToString(), Guid.NewGuid().ToString(),
        "portal", "127.0.0.1", "TestAgent");

    [Fact]
    public async Task ExecuteAsync_WithValidCredentials_ReturnsTokenPair()
    {
        // Arrange
        var user = UserTestFactory.CreateActive();
        var tenantId = Guid.Parse(ValidCommand.TenantId);
        var tenantProductId = Guid.Parse(ValidCommand.TenantProductId);

        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(user);
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>())
                       .Returns(UserTenantTestFactory.CreateActive());
        _userTenantProductRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>())
                               .Returns(UserTenantProductTestFactory.CreateActive());
        _authResolver.ResolveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>())
                     .Returns(AuthContextTestFactory.Create());
        _tokenService.GenerateAccessToken(Arg.Any<AuthorizationContext>()).Returns("access.jwt");
        _tokenService.GenerateRefreshToken().Returns("raw-refresh");
        _tokenService.HashRefreshToken(Arg.Any<string>()).Returns("hashed");

        // Act
        var result = await CreateSut().ExecuteAsync(ValidCommand);

        // Assert
        Assert.Equal("access.jwt", result.AccessToken);
        Assert.Equal("raw-refresh", result.RefreshToken);
        Assert.Equal("Bearer", result.TokenType);
        await _sessionRepo.Received(1).AddAsync(Arg.Any<Session>());
        await _eventPublisher.Received(1).PublishAsync(Arg.Any<IDomainEvent>());
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserNotFound_ThrowsInvalidCredentialsException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns((User?)null);

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenPasswordInvalid_ThrowsInvalidCredentialsException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(false);

        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenUserInactive_ThrowsUserInactiveException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(UserTestFactory.CreateInactive());

        await Assert.ThrowsAsync<UserInactiveException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenEmailNotConfirmed_ThrowsEmailNotConfirmedException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(UserTestFactory.CreatePending());

        await Assert.ThrowsAsync<EmailNotConfirmedException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoTenantAccess_ThrowsNoTenantAccessException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>()).Returns((UserTenant?)null);

        await Assert.ThrowsAsync<NoTenantAccessException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoProductAccess_ThrowsNoProductAccessException()
    {
        _userRepo.FindByEmailAsync(Arg.Any<string>()).Returns(UserTestFactory.CreateActive());
        _passwordService.Verify(Arg.Any<string>(), Arg.Any<string>()).Returns(true);
        _userTenantRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>())
                       .Returns(UserTenantTestFactory.CreateActive());
        _userTenantProductRepo.FindActiveAsync(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<string>())
                               .Returns((UserTenantProduct?)null);

        await Assert.ThrowsAsync<NoProductAccessException>(
            () => CreateSut().ExecuteAsync(ValidCommand));
    }
}
```

### 9.4 Test Factories

```csharp
// tests/Mytril.Identity.Application.Tests/Fixtures/UserTestFactory.cs
public static class UserTestFactory
{
    public static User CreateActive(string email = "user@test.com")
    {
        var user = User.Create("Test User", new Email(email), "hash");
        user.ConfirmEmail(); // activa e confirma
        return user;
    }

    public static User CreatePending(string email = "pending@test.com") =>
        User.Create("Pending User", new Email(email), "hash");

    public static User CreateInactive()
    {
        var user = CreateActive("inactive@test.com");
        // via reflection ou método de domínio
        typeof(User).GetProperty(nameof(User.Status))!
            .SetValue(user, UserStatusEnum.Inactive);
        return user;
    }
}
```

### 9.5 Testes de Integração (Endpoint)

```csharp
// tests/Mytril.Identity.Integration.Tests/Auth/LoginEndpointTests.cs
public class LoginEndpointTests(IdentityWebApplicationFactory factory)
    : IClassFixture<IdentityWebApplicationFactory>
{
    [Fact]
    public async Task POST_Login_WithValidCredentials_Returns200WithTokens()
    {
        var client = factory.CreateClient();
        var body = new { email = "admin@test.com", password = "Teste@1234",
                         tenantId = factory.SeedTenantId,
                         tenantProductId = factory.SeedProductId,
                         accessContext = "portal" };

        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", body);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var json = await resp.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(json!.RootElement.GetProperty("accessToken").GetString());
        Assert.NotNull(json.RootElement.GetProperty("refreshToken").GetString());
    }

    [Fact]
    public async Task POST_Login_WithWrongPassword_Returns401()
    {
        var client = factory.CreateClient();
        var body = new { email = "admin@test.com", password = "WrongPass@1",
                         tenantId = factory.SeedTenantId,
                         tenantProductId = factory.SeedProductId,
                         accessContext = "portal" };

        var resp = await client.PostAsJsonAsync("/api/v1/auth/login", body);

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
        var error = await resp.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.Equal("AUTH_INVALID_CREDENTIALS",
            error!.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task POST_Refresh_WithValidToken_RotatesToken()
    {
        var client = factory.CreateClient();
        // Login first
        var loginResp = await LoginAsync(client, factory);
        var firstRefresh = loginResp!.RootElement.GetProperty("refreshToken").GetString();

        // Refresh
        var resp = await client.PostAsJsonAsync("/api/v1/auth/refresh",
            new { refreshToken = firstRefresh });

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var newTokens = await resp.Content.ReadFromJsonAsync<JsonDocument>();
        var newRefresh = newTokens!.RootElement.GetProperty("refreshToken").GetString();

        // Token deve ser diferente (rotacionado)
        Assert.NotEqual(firstRefresh, newRefresh);
    }

    [Fact]
    public async Task POST_Refresh_WithReuseDetected_Returns401AndRevokesFamily()
    {
        var client = factory.CreateClient();
        var loginResp = await LoginAsync(client, factory);
        var firstRefresh = loginResp!.RootElement.GetProperty("refreshToken").GetString();

        // Usar uma vez (rotaciona)
        await client.PostAsJsonAsync("/api/v1/auth/refresh", new { refreshToken = firstRefresh });

        // Tentar reutilizar o token antigo (reuse attack)
        var reuseResp = await client.PostAsJsonAsync("/api/v1/auth/refresh",
            new { refreshToken = firstRefresh });

        Assert.Equal(HttpStatusCode.Unauthorized, reuseResp.StatusCode);
    }

    private static async Task<JsonDocument?> LoginAsync(
        HttpClient client, IdentityWebApplicationFactory factory)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/auth/login",
            new { email = "admin@test.com", password = "Teste@1234",
                  tenantId = factory.SeedTenantId,
                  tenantProductId = factory.SeedProductId,
                  accessContext = "portal" });
        return await resp.Content.ReadFromJsonAsync<JsonDocument>();
    }
}
```

### 9.6 WebApplicationFactory

```csharp
// tests/Mytril.Identity.Integration.Tests/Fixtures/IdentityWebApplicationFactory.cs
public class IdentityWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16")
        .Build();

    public string SeedTenantId { get; private set; } = string.Empty;
    public string SeedProductId { get; private set; } = string.Empty;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Substituir connection string pelo container de teste
            var descriptor = services.Single(d =>
                d.ServiceType == typeof(DbContextOptions<IdentityDbContext>));
            services.Remove(descriptor);
            services.AddDbContext<IdentityDbContext>(opts =>
                opts.UseNpgsql(_postgres.GetConnectionString()));
        });
    }

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await db.Database.MigrateAsync();
        await SeedTestDataAsync(db);
    }

    public new async Task DisposeAsync() => await _postgres.DisposeAsync();

    private async Task SeedTestDataAsync(IdentityDbContext db)
    {
        // Criar tenant + produto + usuário admin para testes de integração
        // ...
    }
}
```

---

## 10. CONFIGURAÇÃO

### 10.1 appsettings.json

```json
{
  "ConnectionStrings": {
    "Postgres": "<connection-string-postgres>",
    "Redis": "localhost:6379"
  },
  "Jwt": {
    "PrivateKeyBase64": "<RSA private key base64>",
    "PublicKeyBase64":  "<RSA public key base64>",
    "AccessTokenTtlMinutes": 15,
    "RefreshTokenTtlMinutes": 15,
    "Issuer": "mytril-identity"
  },
  "RateLimit": {
    "LoginMaxRequests": 30,
    "LoginWindowSeconds": 60,
    "ResendConfirmationMaxRequests": 3,
    "ResendConfirmationWindowSeconds": 600
  },
  "Argon2": {
    "MemoryCost": 65536,
    "TimeCost": 3,
    "Threads": 4
  },
  "Serilog": {
    "MinimumLevel": "Information",
    "WriteTo": [{ "Name": "Console", "Args": { "formatter": "Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact" } }],
    "Enrich": ["FromLogContext", "WithMachineName", "WithThreadId"]
  }
}
```

---

## 11. BOAS PRÁTICAS — OBRIGATÓRIAS

### Logs — campos proibidos

**Nunca** logar os seguintes campos:
- `password` ou `passwordHash`
- `accessToken` ou qualquer JWT
- `refreshToken` ou `refreshTokenHash`
- `tokenHash`

Sempre usar `traceId` e `correlationId` em todos os logs.

### Respostas de erro — anti-enumeração

Em erros de credenciais (`AUTH_INVALID_CREDENTIALS`), **nunca** diferenciar "usuário não encontrado" de "senha incorreta" ou "usuário deletado". A resposta deve ser sempre idêntica.

### Soft Delete — queries

Todo acesso ao banco deve passar pelo `HasQueryFilter` configurado no EF Core. **Nunca** escrever `WHERE deleted_at IS NULL` manualmente nos repositórios — o filtro global garante isso automaticamente.

Para consultas administrativas que necessitem de registros deletados, usar explicitamente:
```csharp
db.Users.IgnoreQueryFilters().Where(...)
```

### Cancelation Token

**Todos** os métodos async devem aceitar e propagar `CancellationToken`. Nunca usar `CancellationToken.None` hardcoded.

### Transações

O `SaveChangesAsync` deve ser chamado **uma única vez** por operação de use case, garantindo atomicidade. O `OutboxEventBus` não salva — quem salva é o use case no final.

---

## 12. CHECKLIST DE IMPLEMENTAÇÃO

Use esta lista na ordem indicada para implementar cada funcionalidade.

### Por Entidade de Domínio
- [ ] Criar Value Objects necessários
- [ ] Criar entidade com construtor privado e factory method
- [ ] Implementar métodos de domínio (mutações)
- [ ] Implementar `SoftDelete` se aplicável
- [ ] Adicionar Domain Events nos métodos
- [ ] Escrever testes unitários da entidade (100% de cobertura)
- [ ] Criar interface de repositório
- [ ] Configurar EF Core (`IEntityTypeConfiguration`)
- [ ] Implementar repositório concreto
- [ ] Escrever teste de integração do repositório com Testcontainers

### Por Use Case
- [ ] Criar `Command` / `Query` (records imutáveis)
- [ ] Criar `Result` (record imutável)
- [ ] **Escrever todos os testes de unidade primeiro (TDD)**
- [ ] Implementar o Use Case
- [ ] Garantir que todos os testes passam
- [ ] Registrar no DI
- [ ] Criar `Request` / `Response` na Api com DataAnnotations (`[Required]`, `[EmailAddress]`, `[MinLength]`, atributos customizados)
- [ ] Criar ou atualizar Controller
- [ ] Escrever teste de integração de endpoint

### Por Evento de Domínio
- [ ] Criar `record` do evento
- [ ] Adicionar publicação no Use Case
- [ ] Implementar subscriber (`IOutboxEventHandler`)
- [ ] Registrar subscriber como keyed service no DI
- [ ] Escrever teste do subscriber

---

## 13. ENDPOINTS REFERÊNCIA RÁPIDA

| Método | Rota | Auth | Use Case | Status Codes |
|--------|------|------|----------|------|
| `POST` | `/api/v1/auth/login` | Público | `LoginUseCase` | 200, 401, 429 |
| `POST` | `/api/v1/auth/refresh` | Público | `RefreshTokenUseCase` | 200, 401, 429 |
| `POST` | `/api/v1/auth/logout` | Bearer | `LogoutUseCase` | 204, 401 |
| `GET`  | `/api/v1/auth/me` | Bearer | `GetMeUseCase` | 200, 401 |
| `POST` | `/api/v1/auth/email/confirm` | Público | `ConfirmEmailUseCase` | 204, 400, 410 |
| `POST` | `/api/v1/auth/email/resend-confirmation` | Público | `ResendConfirmationUseCase` | 200, 429 |

---

## 14. COMANDOS ÚTEIS

```bash
# Criar solução e projetos
dotnet new sln -n Mytril.Identity
dotnet new classlib -n Mytril.Identity.Domain        -o src/Mytril.Identity.Domain
dotnet new classlib -n Mytril.Identity.Application   -o src/Mytril.Identity.Application
dotnet new classlib -n Mytril.Identity.Infrastructure -o src/Mytril.Identity.Infrastructure
dotnet new webapi   -n Mytril.Identity.Api           -o src/Mytril.Identity.Api
dotnet new xunit    -n Mytril.Identity.Domain.Tests  -o tests/Mytril.Identity.Domain.Tests
dotnet new xunit    -n Mytril.Identity.Application.Tests -o tests/Mytril.Identity.Application.Tests
dotnet new xunit    -n Mytril.Identity.Integration.Tests -o tests/Mytril.Identity.Integration.Tests

# Adicionar referências (Clean Architecture)
dotnet add src/Mytril.Identity.Application/Mytril.Identity.Application.csproj reference \
  src/Mytril.Identity.Domain/Mytril.Identity.Domain.csproj

dotnet add src/Mytril.Identity.Infrastructure/Mytril.Identity.Infrastructure.csproj reference \
  src/Mytril.Identity.Domain/Mytril.Identity.Domain.csproj

dotnet add src/Mytril.Identity.Api/Mytril.Identity.Api.csproj reference \
  src/Mytril.Identity.Application/Mytril.Identity.Application.csproj \
  src/Mytril.Identity.Infrastructure/Mytril.Identity.Infrastructure.csproj

# Migrations
dotnet ef migrations add InitialCreate \
  --project src/Mytril.Identity.Infrastructure \
  --startup-project src/Mytril.Identity.Api

dotnet ef database update \
  --project src/Mytril.Identity.Infrastructure \
  --startup-project src/Mytril.Identity.Api

# Rodar testes
dotnet test --collect:"XPlat Code Coverage"
```

---

## 15. REFERÊNCIAS

- Documento de arquitetura: `Arquitetura-Software-API-Login-V1.1.md`
- [Clean Architecture — Robert C. Martin](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
- [Domain-Driven Design — Eric Evans]
- [EF Core — Global Query Filters](https://learn.microsoft.com/ef/core/querying/filters)
- [ASP.NET Core — Minimal API / Controllers](https://learn.microsoft.com/aspnet/core)
- [Testcontainers .NET](https://dotnet.testcontainers.org)
- [Argon2 .NET](https://github.com/mheyman/Isopoh.Cryptography.Argon2)
- [NSubstitute](https://nsubstitute.github.io)
