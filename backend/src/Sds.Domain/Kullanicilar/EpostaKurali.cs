namespace Sds.Domain.Kullanicilar;

public static class EpostaKurali
{
    /// <summary>E-postayı karşılaştırma ve saklama için tek biçime getirir (boşluk kırpılır, küçük harf).</summary>
    public static string Normallestir(string eposta)
    {
        var e = (eposta ?? string.Empty).Trim().ToLowerInvariant();
        var at = e.IndexOf('@');
        if (at <= 0 || at != e.LastIndexOf('@') || at == e.Length - 1)
        {
            throw new IsKuraliHatasi("Geçerli bir e-posta adresi giriniz.");
        }

        return e;
    }
}
