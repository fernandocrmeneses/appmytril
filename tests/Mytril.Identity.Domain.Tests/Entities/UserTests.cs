using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Enums;
using Mytril.Identity.Domain.Events;
using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Domain.Tests.Entities;

public sealed class UserTests
{
    [Fact]
    public void Create_WithValidData_SetsPendingConfirmation()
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
    public void EnsureCanAuthenticate_WhenDeleted_ThrowsInvalidCredentialsException()
    {
        var user = User.Create("Test", new Email("test@test.com"), "hash");
        user.ConfirmEmail();
        user.SoftDelete(Guid.NewGuid());

        Assert.Throws<InvalidCredentialsException>(() => user.EnsureCanAuthenticate());
    }

    [Fact]
    public void SoftDelete_AddsDomainEvent()
    {
        var user = User.Create("Test", new Email("t@t.com"), "h");
        user.SoftDelete(Guid.NewGuid());

        Assert.Single(user.DomainEvents);
        Assert.IsType<EntitySoftDeletedEvent>(user.DomainEvents[0]);
    }
}

