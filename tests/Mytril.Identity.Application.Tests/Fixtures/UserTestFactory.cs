using Mytril.Identity.Domain.Entities;
using Mytril.Identity.Domain.Enums;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Application.Tests.Fixtures;

public static class UserTestFactory
{
    public static User CreateActive(string email = "user@test.com")
    {
        var user = User.Create("Test User", new Email(email), "hash");
        user.ConfirmEmail();
        return user;
    }

    public static User CreatePending(string email = "pending@test.com") =>
        User.Create("Pending User", new Email(email), "hash");

    public static User CreateInactive()
    {
        var user = CreateActive("inactive@test.com");
        SetStatus(user, UserStatusEnum.Inactive);
        return user;
    }

    private static void SetStatus(User user, UserStatusEnum status)
    {
        var property = typeof(User).GetProperty(nameof(User.Status));
        property?.SetValue(user, status);
    }
}

