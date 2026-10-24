using System.Globalization;

namespace Sds.Domain.Ogrenciler;

public static class AdSoyadKurali
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Baştaki/sondaki boşlukları atar, aradaki boşlukları teke indirir. Harf büyüklüğüne dokunmaz.</summary>
    public static string Normallestir(string? ham) =>
        string.Join(' ', (ham ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string Birlestir(string? ad, string? soyad) =>
        Normallestir($"{ad} {soyad}");

    /// <summary>
    /// İki ad soyad aynı kişiyi mi gösteriyor: boşluklar ve Türkçe kurallarına göre büyük/küçük harf farkı yok sayılır
    /// ("ılgın" = "ILGIN", "irem" = "İREM"); harf farkı (ı/i dahil) farklı ad sayılır.
    /// </summary>
    public static bool AyniMi(string? a, string? b) =>
        string.Equals(Normallestir(a).ToUpper(Turkce), Normallestir(b).ToUpper(Turkce), StringComparison.Ordinal);

    /// <summary>
    /// Optikteki ad sınıf listesindekiyle uyumlu mu (eşleştirme ekranındaki "ad farklı" işareti için; kural değil, ipucu):
    /// Türkçe harfler ASCII'ye indirilerek karşılaştırılır (optik okuyucular Ç, Ş ... yazamayabilir) ve
    /// optik alanı kısa olduğundan kesilmiş ad, tam adın başı ise uyumlu sayılır.
    /// </summary>
    public static bool UyumluMu(string? optikteki, string? listedeki)
    {
        var a = TurkceMetin.AsciiBuyukHarf(Normallestir(optikteki));
        var b = TurkceMetin.AsciiBuyukHarf(Normallestir(listedeki));
        return a.Length > 0 && b.Length > 0 && (b.StartsWith(a, StringComparison.Ordinal) || a.StartsWith(b, StringComparison.Ordinal));
    }

    /// <summary>Tek harf hatasına (okuyucunun yanlış ya da eksik okuduğu harf) yalnızca bu uzunluktaki adlarda göz yumulur.</summary>
    public const int HarfHatasiEnKisaAd = 8;

    /// <summary>
    /// Ad soyada göre eşleştirme önerisi için güçlü benzerlik (onay ister): Türkçe harf, büyük/küçük harf ve boşluk farkı yok sayılınca
    /// iki ad aynıysa; optikteki ad (en az iki kelime) alan kısa olduğu için kesilmiş ve listedeki adın başıysa; ya da en az
    /// <see cref="HarfHatasiEnKisaAd"/> karakterlik adlarda tek harf farkı varsa.
    /// </summary>
    public static bool GucluBenzerMi(string? optikteki, string? listedeki)
    {
        var a = TurkceMetin.AsciiBuyukHarf(Normallestir(optikteki));
        var b = TurkceMetin.AsciiBuyukHarf(Normallestir(listedeki));
        if (a.Length == 0 || b.Length == 0)
        {
            return false;
        }

        if (a == b)
        {
            return true;
        }

        if (a.Contains(' ') && b.StartsWith(a, StringComparison.Ordinal))
        {
            return true;
        }

        return Math.Min(a.Length, b.Length) >= HarfHatasiEnKisaAd && TekHarfFarkliMi(a, b);
    }

    /// <summary>Bir harf değişmiş, eklenmiş ya da düşmüş (düzenleme uzaklığı 1).</summary>
    private static bool TekHarfFarkliMi(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1)
        {
            return false;
        }

        var (kisa, uzun) = a.Length <= b.Length ? (a, b) : (b, a);
        var i = 0;
        while (i < kisa.Length && kisa[i] == uzun[i])
        {
            i++;
        }

        return kisa.Length == uzun.Length
            ? kisa[(i + 1)..] == uzun[(i + 1)..]
            : kisa[i..] == uzun[(i + 1)..];
    }
}
