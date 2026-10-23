namespace Sds.Domain.Dersler;

/// <summary>
/// Dönem Değerlendirme kartı en az iki sınav girilmeden açılmaz: Vize + Final ya da Vize + Bütünleme (GEREKSINIMLER §6).
/// </summary>
public static class DonemDegerlendirmeKurali
{
    public const string KapaliAciklamasi =
        "Dönem değerlendirmesi için en az iki sınav girilmelidir: Vize + Final ya da Vize + Bütünleme.";

    public static bool AcilabilirMi(IEnumerable<SinavTuru> girilenSinavlar)
    {
        var kume = girilenSinavlar.ToHashSet();
        return kume.Contains(SinavTuru.Vize) && (kume.Contains(SinavTuru.Final) || kume.Contains(SinavTuru.Butunleme));
    }
}
