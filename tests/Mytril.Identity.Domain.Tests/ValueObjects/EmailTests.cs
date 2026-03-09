using Mytril.Identity.Domain.Exceptions;
using Mytril.Identity.Domain.ValueObjects;

namespace Mytril.Identity.Domain.Tests.ValueObjects;

public sealed class EmailTests
{
    [Theory]
    [InlineData("")]
    [InlineData("invalid")]
    [InlineData("@domain.com")]
    public void Email_WithInvalidValue_Throws(string input)
    {
        Assert.Throws<DomainValidationException>(() => new Email(input));
    }

    [Fact]
    public void Email_NormalizesValue()
    {
        var email = new Email("  USER@Test.com  ");
        Assert.Equal("user@test.com", email.Value);
    }
}

