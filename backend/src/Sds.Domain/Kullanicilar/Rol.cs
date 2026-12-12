namespace Sds.Domain.Kullanicilar;

/// <summary>
/// Kullanıcı rolleri (GEREKSINIMLER-v2 §1). Bir kullanıcı birden fazla rol taşıyabilir (bayrak), örn. bölüm başkanı aynı zamanda
/// öğretim elemanı olabilir. Sayısal değerler eski rollerle uyumludur: eski Admin (1) → Dekanlık, eski Öğretim Üyesi (2) → Öğretim Elemanı.
/// </summary>
[Flags]
public enum Rol
{
    Yok = 0,

    /// <summary>Fakülte düzeyi: dönemler, bölümler, notlandırma ve optik form ayarları, tüm işlem kayıtları.</summary>
    Dekanlik = 1,

    /// <summary>Sorumlu olduğu derslerde tüm sınav işlemleri; dersine yardımcı atar, raporu gönderir.</summary>
    OgretimElemani = 2,

    /// <summary>Kendi bölümü: dersler, bölüm kullanıcıları, eğitmen atama, gönderilen raporlar.</summary>
    BolumBaskani = 4,

    /// <summary>Yalnız atandığı derslerde sınav işlemleri; yardımcı atayamaz, rapor gönderemez.</summary>
    Yardimci = 8,
}
