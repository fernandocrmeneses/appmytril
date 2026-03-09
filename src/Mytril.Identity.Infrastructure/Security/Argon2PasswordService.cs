using Isopoh.Cryptography.Argon2;
using Mytril.Identity.Domain.Services;

namespace Mytril.Identity.Infrastructure.Security;

public sealed class Argon2PasswordService : IPasswordService
{
    public string Hash(string password) => Argon2.Hash(password);

    public bool Verify(string password, string hash) => Argon2.Verify(hash, password);
}

