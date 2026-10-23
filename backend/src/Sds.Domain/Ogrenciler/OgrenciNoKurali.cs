namespace Sds.Domain.Ogrenciler;

/// <summary>Öğrenci numaraları her zaman metindir; baştaki sıfırlar korunur (GEREKSINIMLER §7.1).</summary>
public static class OgrenciNoKurali
{
    public const string GeciciOnek = "BOS-";

    /// <summary>Optik okuyucunun okuyamadığı haneler boşluk, <c>*</c> veya <c>-</c> olur; hiç hane okunmadıysa numara boştur.</summary>
    public static bool BosMu(string ham) => ham.All(c => char.IsWhiteSpace(c) || c is '*' or '-');

    public static string Normallestir(string ham) => ham.Trim();

    public static bool GecerliMi(string no) => no.Length > 0 && no.All(char.IsAsciiDigit);

    /// <summary>Numarası boş optik kaydına verilen geçici numara; eşleştirme adımında elle eşleştirilir.</summary>
    public static string GeciciNumara(int sira) => $"{GeciciOnek}{sira:D2}";

    public static bool GeciciMi(string no) => no.StartsWith(GeciciOnek, StringComparison.Ordinal);
}
