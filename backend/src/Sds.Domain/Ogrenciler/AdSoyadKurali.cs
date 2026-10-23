namespace Sds.Domain.Ogrenciler;

public static class AdSoyadKurali
{
    /// <summary>Baştaki/sondaki boşlukları atar, aradaki boşlukları teke indirir. Harf büyüklüğüne dokunmaz.</summary>
    public static string Normallestir(string? ham) =>
        string.Join(' ', (ham ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static string Birlestir(string? ad, string? soyad) =>
        Normallestir($"{ad} {soyad}");
}
