namespace Sds.Domain.Optik;

/// <summary>
/// Optik cevap karakterleri (GEREKSINIMLER §7.1): A–E geçerlidir, küçük harf büyüğe çevrilir;
/// boşluk, <c>*</c> (çift işaretleme) ve diğer her şey boş/geçersiz sayılır ve <see cref="Bos"/> ile tutulur.
/// </summary>
public static class CevapKurali
{
    public const char Bos = '-';
    public const string GecerliSiklar = "ABCDE";

    public static char Normallestir(char ham)
    {
        var buyuk = char.ToUpperInvariant(ham);
        return GecerliSiklar.Contains(buyuk) ? buyuk : Bos;
    }

    public static string Normallestir(string ham) => string.Create(ham.Length, ham, (hedef, kaynak) =>
    {
        for (var i = 0; i < kaynak.Length; i++)
        {
            hedef[i] = Normallestir(kaynak[i]);
        }
    });

    /// <summary>Normalleştirir; kısa kalan kısmı <see cref="Bos"/> ile tamamlar, fazlasını keser.</summary>
    public static string Normallestir(string ham, int uzunluk)
    {
        var normal = Normallestir(ham.Length > uzunluk ? ham[..uzunluk] : ham);
        return normal.PadRight(uzunluk, Bos);
    }
}
