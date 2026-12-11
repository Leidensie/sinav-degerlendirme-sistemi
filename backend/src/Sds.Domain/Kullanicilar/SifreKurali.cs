namespace Sds.Domain.Kullanicilar;

public static class SifreKurali
{
    public const int EnAzUzunluk = 8;

    /// <summary>Yeni şifrenin kurallara uymayan yönlerini döner; boş liste = geçerli.</summary>
    public static IReadOnlyList<string> Dogrula(string sifre)
    {
        var hatalar = new List<string>();
        if (string.IsNullOrEmpty(sifre) || sifre.Length < EnAzUzunluk)
        {
            hatalar.Add($"Şifre en az {EnAzUzunluk} karakter olmalıdır.");
        }

        if (!string.IsNullOrEmpty(sifre) && !sifre.Any(char.IsLetter))
        {
            hatalar.Add("Şifre en az bir harf içermelidir.");
        }

        if (!string.IsNullOrEmpty(sifre) && !sifre.Any(char.IsDigit))
        {
            hatalar.Add("Şifre en az bir rakam içermelidir.");
        }

        return hatalar;
    }
}
