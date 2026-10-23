namespace Sds.Domain.Sinavlar;

public enum SinavFormati
{
    CoktanSecmeli = 1,
    AcikUclu = 2,
}

/// <summary>Sihirbaz bitene kadar sınav taslaktır; taslak da derste "sınav kaydı" sayılır (ders silinemez).</summary>
public enum SinavDurumu
{
    Taslak = 1,
    Tamamlandi = 2,
}

public enum DosyaTuru
{
    Optik = 1,
    SinifListesi = 2,
}

/// <summary>Optik kaydı ile sınıf listesi öğrencisinin nasıl eşleştiği (GEREKSINIMLER §7.3).</summary>
public enum EslesmeKaynagi
{
    /// <summary>Numara birebir aynı; sistem kendisi eşleştirdi.</summary>
    Otomatik = 1,

    /// <summary>Benzer numara önerisi hoca tarafından onaylandı.</summary>
    Oneri = 2,

    /// <summary>Hoca elle eşleştirdi.</summary>
    Elle = 3,
}

/// <summary>Sınav öğrencisinin durumu. Girmeyen ve göz ardı edilen öğrenciler istatistiklere katılmaz.</summary>
public enum OgrenciDurumu
{
    Girdi = 1,
    Girmedi = 2,
    GozArdi = 3,
}
