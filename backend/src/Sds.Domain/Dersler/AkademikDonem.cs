namespace Sds.Domain.Dersler;

/// <summary>Dönemin yaşam döngüsü (GEREKSINIMLER-v2 §1, Dekanlık).</summary>
public enum AkademikDonemDurumu
{
    /// <summary>Ders eklenir, sınavlar girilir.</summary>
    Acik,

    /// <summary>Yeni ders eklenemez; mevcut sınavlarda çalışma sürer (notların tamamlanması).</summary>
    Kapali,

    /// <summary>Salt okunur: hiçbir kayıt değiştirilemez, raporlar görüntülenir.</summary>
    Arsiv,
}

/// <summary>Bir akademik yılın Güz ya da Bahar dönemi. (Yil, Donem) tekildir; Dekanlık açar, kapatır, arşivler.</summary>
public class AkademikDonem
{
    public Guid Id { get; private set; }

    /// <summary>"2026-2027" biçiminde.</summary>
    public string Yil { get; private set; } = string.Empty;

    public Donem Donem { get; private set; }

    public AkademikDonemDurumu Durum { get; private set; }

    public bool SaltOkunur => Durum == AkademikDonemDurumu.Arsiv;

    private AkademikDonem()
    {
    }

    public AkademikDonem(AkademikYil yil, Donem donem)
    {
        Id = Guid.NewGuid();
        Yil = yil.ToString();
        Donem = donem;
        Durum = AkademikDonemDurumu.Acik;
    }

    /// <summary>Açık ↔ Kapalı, Kapalı → Arşiv; arşivlenmiş dönem geri açılmaz (salt okunur kalır).</summary>
    public void DurumDegistir(AkademikDonemDurumu yeni)
    {
        if (!Enum.IsDefined(yeni))
        {
            throw new IsKuraliHatasi("Dönem durumu geçersiz.");
        }

        if (yeni == Durum)
        {
            return;
        }

        if (Durum == AkademikDonemDurumu.Arsiv)
        {
            throw new IsKuraliHatasi("Arşivlenmiş dönem yeniden açılamaz.");
        }

        if (yeni == AkademikDonemDurumu.Arsiv && Durum != AkademikDonemDurumu.Kapali)
        {
            throw new IsKuraliHatasi("Dönem arşivlenmeden önce kapatılmalıdır.");
        }

        Durum = yeni;
    }

    /// <summary>Yeni ders yalnız açık döneme eklenir.</summary>
    public void DersEklenebilirMi()
    {
        if (Durum != AkademikDonemDurumu.Acik)
        {
            throw new IsKuraliHatasi($"{Yil} {(Donem == Donem.Guz ? "Güz" : "Bahar")} dönemi {(Durum == AkademikDonemDurumu.Kapali ? "kapatılmış" : "arşivlenmiş")}; yeni ders eklenemez.");
        }
    }

    public AkademikYil AkademikYil => AkademikYil.Ayristir(Yil);
}
