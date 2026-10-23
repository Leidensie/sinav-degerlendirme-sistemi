namespace Sds.Domain.Dersler;

/// <summary>Ders yalnızca hiç sınav kaydı yoksa silinebilir (sınavlar ve notlar arşivde kalmalı).</summary>
public static class DersSilmeKurali
{
    public static bool SilinebilirMi(IEnumerable<SinavTuru> girilenSinavlar) => !girilenSinavlar.Any();

    public static void Denetle(IEnumerable<SinavTuru> girilenSinavlar)
    {
        var liste = girilenSinavlar.Distinct().Order().ToList();
        if (liste.Count > 0)
        {
            throw new IsKuraliHatasi(
                $"Bu derste sınav kaydı ({string.Join(", ", liste.Select(SinavTuruAdi))}) olduğu için ders silinemez. Önce sınavları silin.");
        }
    }

    public static string SinavTuruAdi(SinavTuru tur) => tur switch
    {
        SinavTuru.Butunleme => "Bütünleme",
        _ => tur.ToString(),
    };
}
