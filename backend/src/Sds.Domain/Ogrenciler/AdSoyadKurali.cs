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
}
