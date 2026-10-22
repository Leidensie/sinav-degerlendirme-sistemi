namespace Sds.Domain.Kullanicilar;

public static class SifreKurali
{
    public const int EnAzUzunluk = 8;

    /// <summary>
    /// Yönetici onayıyla sıfırlanan şifre: e-postanın @ öncesi + personel numarası + "*".
    /// Örn. ali@selcuk.edu.tr, 12345 → "ali12345*" (GEREKSINIMLER §4).
    /// </summary>
    public static string SifirlamaSifresi(string eposta, string personelNo)
    {
        var normal = EpostaKurali.Normallestir(eposta);
        return normal[..normal.IndexOf('@')] + personelNo.Trim() + "*";
    }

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
