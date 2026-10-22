using Microsoft.AspNetCore.Identity;
using Sds.Application.Auth;
using Sds.Domain.Kullanicilar;

namespace Sds.Infrastructure.Kimlik;

/// <summary>ASP.NET Identity <see cref="PasswordHasher{TUser}"/> (PBKDF2) üzerine ince sarmalayıcı.</summary>
public class SifreHasher : ISifreHasher
{
    private readonly PasswordHasher<Kullanici> _hasher = new();

    public string Hashle(string sifre) => _hasher.HashPassword(null!, sifre);

    public bool Dogrula(string hash, string sifre) =>
        _hasher.VerifyHashedPassword(null!, hash, sifre) != PasswordVerificationResult.Failed;
}
