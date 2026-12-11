using System.Security.Cryptography;
using Sds.Domain.Kullanicilar;

namespace Sds.Application.Auth;

/// <summary>İlk ve sıfırlanan şifreleri üretir (GEREKSINIMLER-v2 §2). Testlerde öngörülebilir bir uygulamayla değiştirilebilir.</summary>
public interface ISifreUretici
{
    string GeciciSifre();
}

/// <summary>Kriptografik rastgele sayılarla <see cref="GeciciSifreKurali"/>'na uyan şifre.</summary>
public class GeciciSifreUretici : ISifreUretici
{
    public string GeciciSifre() => GeciciSifreKurali.Uret(RandomNumberGenerator.GetInt32);
}
