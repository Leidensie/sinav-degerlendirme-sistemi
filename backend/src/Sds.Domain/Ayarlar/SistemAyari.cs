namespace Sds.Domain.Ayarlar;

/// <summary>Yönetici ayarı (GEREKSINIMLER §14): anahtar + JSON değer. Okuma/yazma Application'daki <c>SistemAyarlari</c>'ndadır.</summary>
public class SistemAyari
{
    public const string OptikFormat = "OptikFormat";
    public const string OptikSinavTuruKodlari = "OptikSinavTuruKodlari";
    public const string AnalizKurallari = "AnalizKurallari";
    public const string NotlandirmaYonetmeligi = "NotlandirmaYonetmeligi";
    public const string HarfNotuSemalari = "HarfNotuSemalari";

    public string Anahtar { get; private set; } = string.Empty;
    public string DegerJson { get; private set; } = string.Empty;
    public DateTimeOffset GuncellemeTarihi { get; private set; }

    private SistemAyari()
    {
    }

    public SistemAyari(string anahtar, string degerJson, DateTimeOffset zaman)
    {
        Anahtar = anahtar;
        DegerJson = degerJson;
        GuncellemeTarihi = zaman;
    }

    public void Guncelle(string degerJson, DateTimeOffset zaman)
    {
        DegerJson = degerJson;
        GuncellemeTarihi = zaman;
    }
}
