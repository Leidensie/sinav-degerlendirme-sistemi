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
}
