using Sds.Domain.Dersler;

namespace Sds.Domain.Raporlar;

public enum RaporTuru
{
    SinavAnalizi = 1,
    DonemDegerlendirmesi = 2,
}

public enum RaporDurumu
{
    Taslak = 0,
    Gonderildi = 1,
    RevizyonIstendi = 2,
}

/// <summary>
/// Sınav analizi ya da dönem değerlendirmesi raporunun bölüm başkanlığına gönderim durumu (GEREKSINIMLER-v2 §4):
/// Taslak → Gönderildi → (Revizyon İstendi → Taslak) … Gönderilmiş rapordaki sınav değişirse rapor kendiliğinden Taslak'a döner.
/// Her geçiş geçmişe yazılır. Ders + tür (+ sınav türü) başına bir kayıt.
/// </summary>
public class RaporGonderimi
{
    public const int AciklamaEnUzun = 1000;

    private readonly List<RaporDurumKaydi> _gecmis = [];

    public Guid Id { get; private set; }
    public Guid DersId { get; private set; }
    public Guid BolumId { get; private set; }
    public RaporTuru Tur { get; private set; }

    /// <summary>Sınav analizinde sınav türü; dönem değerlendirmesinde boş.</summary>
    public SinavTuru? SinavTuru { get; private set; }

    public RaporDurumu Durum { get; private set; }
    public DateTimeOffset? GonderimTarihi { get; private set; }
    public Guid? GonderenId { get; private set; }

    /// <summary>Son revizyon isteğinin açıklaması (yeniden gönderilince silinir).</summary>
    public string? RevizyonAciklamasi { get; private set; }

    public IReadOnlyCollection<RaporDurumKaydi> Gecmis => _gecmis;

    private RaporGonderimi()
    {
    }

    public RaporGonderimi(Guid dersId, Guid bolumId, RaporTuru tur, SinavTuru? sinavTuru)
    {
        if ((tur == RaporTuru.SinavAnalizi) != sinavTuru.HasValue)
        {
            throw new ArgumentException("Sınav analizinde sınav türü verilmeli, dönem değerlendirmesinde verilmemelidir.", nameof(sinavTuru));
        }

        Id = Guid.NewGuid();
        DersId = dersId;
        BolumId = bolumId;
        Tur = tur;
        SinavTuru = sinavTuru;
        Durum = RaporDurumu.Taslak;
    }

    public void Gonder(Guid kullaniciId, string kullaniciAdi, DateTimeOffset zaman)
    {
        if (Durum == RaporDurumu.Gonderildi)
        {
            throw new IsKuraliHatasi("Bu rapor zaten bölüm başkanlığına gönderildi.");
        }

        Durum = RaporDurumu.Gonderildi;
        GonderimTarihi = zaman;
        GonderenId = kullaniciId;
        RevizyonAciklamasi = null;
        _gecmis.Add(new RaporDurumKaydi(Id, zaman, kullaniciId, kullaniciAdi, Durum, null));
    }

    public void RevizyonIste(Guid kullaniciId, string kullaniciAdi, DateTimeOffset zaman, string aciklama)
    {
        if (Durum != RaporDurumu.Gonderildi)
        {
            throw new IsKuraliHatasi("Yalnız gönderilmiş rapor için revizyon istenebilir.");
        }

        var temiz = aciklama?.Trim() ?? string.Empty;
        if (temiz.Length == 0)
        {
            throw new IsKuraliHatasi("Revizyon isteğinin açıklamasını yazınız.");
        }

        if (temiz.Length > AciklamaEnUzun)
        {
            throw new IsKuraliHatasi($"Açıklama en fazla {AciklamaEnUzun} karakter olabilir.");
        }

        Durum = RaporDurumu.RevizyonIstendi;
        RevizyonAciklamasi = temiz;
        _gecmis.Add(new RaporDurumKaydi(Id, zaman, kullaniciId, kullaniciAdi, Durum, temiz));
    }

    /// <summary>Raporun dayandığı sınav değişti: gönderilmiş ya da revizyondaki rapor Taslak'a döner. Taslakta bir şey olmaz.</summary>
    /// <returns>Durum değiştiyse true.</returns>
    public bool TaslagaDondur(DateTimeOffset zaman, string neden)
    {
        if (Durum == RaporDurumu.Taslak)
        {
            return false;
        }

        Durum = RaporDurumu.Taslak;
        _gecmis.Add(new RaporDurumKaydi(Id, zaman, null, "Sistem", Durum, neden));
        return true;
    }
}

public class RaporDurumKaydi
{
    public Guid Id { get; private set; }
    public Guid RaporId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }
    public Guid? KullaniciId { get; private set; }
    public string KullaniciAdi { get; private set; } = string.Empty;
    public RaporDurumu Durum { get; private set; }
    public string? Aciklama { get; private set; }

    private RaporDurumKaydi()
    {
    }

    internal RaporDurumKaydi(Guid raporId, DateTimeOffset tarih, Guid? kullaniciId, string kullaniciAdi, RaporDurumu durum, string? aciklama)
    {
        Id = Guid.NewGuid();
        RaporId = raporId;
        Tarih = tarih;
        KullaniciId = kullaniciId;
        KullaniciAdi = kullaniciAdi;
        Durum = durum;
        Aciklama = aciklama;
    }
}
