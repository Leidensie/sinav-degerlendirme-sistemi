namespace Sds.Domain.Ogrenciler;

/// <summary>Öğrenci numaraları her zaman metindir; baştaki sıfırlar korunur (GEREKSINIMLER §7.1).</summary>
public static class OgrenciNoKurali
{
    public const string GeciciOnek = "BOS-";

    /// <summary>Optik okuyucunun okuyamadığı haneler boşluk, <c>*</c> veya <c>-</c> olur; hiç hane okunmadıysa numara boştur.</summary>
    public static bool BosMu(string ham) => ham.All(OkunamayanHaneMi);

    /// <summary>Optik okuyucunun okuyamadığı hane işareti: boşluk, <c>*</c> veya <c>-</c>.</summary>
    public static bool OkunamayanHaneMi(char c) => char.IsWhiteSpace(c) || c is '*' or '-';

    /// <summary>
    /// Bazı haneleri okunamamış numara (örn. <c>"2433120 5"</c>, <c>"24331204 "</c>; optik numara alanı kırpılmaz): en az bir rakam ve en az bir okunamayan hane var, başka karakter yok.
    /// Eşleştirmede okunamayan hane joker sayılır (<c>BenzerNumaraKurali.JokerHane</c>).
    /// </summary>
    public static bool OkunamayanHaneliMi(string no) =>
        no.Any(char.IsAsciiDigit) && no.Any(OkunamayanHaneMi) && no.All(c => char.IsAsciiDigit(c) || OkunamayanHaneMi(c));

    /// <summary>
    /// Optikte cevap anahtarı satırının numarası: tamamı sıfır (gerçek formda <c>000000000</c>). Bu satırlar öğrenci sayılmaz;
    /// 2. adımda kitapçıklarına göre anahtar olarak önerilir.
    /// </summary>
    public static bool AnahtarNumarasiMi(string no) => no.Length > 0 && no.All(c => c == '0');

    public static string Normallestir(string ham) => ham.Trim();

    public static bool GecerliMi(string no) => no.Length > 0 && no.All(char.IsAsciiDigit);

    /// <summary>Numarası boş optik kaydına verilen geçici numara; eşleştirme adımında elle eşleştirilir.</summary>
    public static string GeciciNumara(int sira) => $"{GeciciOnek}{sira:D2}";

    public static bool GeciciMi(string no) => no.StartsWith(GeciciOnek, StringComparison.Ordinal);
}
