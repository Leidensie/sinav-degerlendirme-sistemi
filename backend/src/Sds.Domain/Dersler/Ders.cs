namespace Sds.Domain.Dersler;

public class Ders
{
    public const int AdEnUzun = 200;
    public const int SinifEnKucuk = 1;
    public const int SinifEnBuyuk = 6;

    private readonly List<DersEgitmen> _egitmenler = [];
    private readonly List<DersYardimci> _yardimcilar = [];

    public Guid Id { get; private set; }

    /// <summary>Normalleştirilmiş ders kodu (<see cref="DersKodu"/>). Bir dönemde aynı kodla tek ders olur.</summary>
    public string Kod { get; private set; } = string.Empty;

    public string Ad { get; private set; } = string.Empty;

    /// <summary>Dersin bölümü; bölüm başkanı yalnız kendi bölümünün derslerini yönetir.</summary>
    public Guid BolumId { get; private set; }

    public Guid AkademikDonemId { get; private set; }
    public AkademikDonem? AkademikDonem { get; private set; }
    public OgretimTuru? OgretimTuru { get; private set; }
    public int? Sinif { get; private set; }

    /// <summary>Ulusal kredi (Bologna aktarımından; elle eklenen derste boş olabilir).</summary>
    public decimal? Kredi { get; private set; }

    /// <summary>AKTS (Bologna aktarımından; elle eklenen derste boş olabilir).</summary>
    public decimal? Akts { get; private set; }

    public Guid OlusturanId { get; private set; }
    public DateTimeOffset OlusturmaTarihi { get; private set; }
    public IReadOnlyCollection<DersEgitmen> Egitmenler => _egitmenler;

    /// <summary>Dersin yardımcı öğretim elemanları (dersin eğitmeni atar ya da kaldırır).</summary>
    public IReadOnlyCollection<DersYardimci> Yardimcilar => _yardimcilar;

    private Ders()
    {
    }

    /// <summary>
    /// Yeni ders. Dersi bölüm başkanı açar; <paramref name="egitmenId"/> verilirse o kişi dersin eğitmeni olur
    /// (eğitmen sonradan da atanabilir).
    /// </summary>
    public Ders(
        string kod, string ad, Guid bolumId, Guid akademikDonemId, OgretimTuru? ogretimTuru, int? sinif, Guid olusturanId, DateTimeOffset zaman, Guid? egitmenId = null)
    {
        Ad = AdDogrula(ad);
        BilgileriDogrula(ogretimTuru, sinif);

        Id = Guid.NewGuid();
        Kod = DersKodu.Dogrula(kod);
        BolumId = bolumId;
        AkademikDonemId = akademikDonemId;
        OgretimTuru = ogretimTuru;
        Sinif = sinif;
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
        if (egitmenId is { } e)
        {
            EgitmenEkle(e);
        }
    }

    /// <summary>Ad, öğretim türü ve sınıf düzenlenebilir; kod ve akademik dönem değişmez.</summary>
    public void Guncelle(string ad, OgretimTuru? ogretimTuru, int? sinif)
    {
        var yeniAd = AdDogrula(ad);
        BilgileriDogrula(ogretimTuru, sinif);
        Ad = yeniAd;
        OgretimTuru = ogretimTuru;
        Sinif = sinif;
    }

    public const decimal KrediEnBuyuk = 60;

    /// <summary>Kredi ve AKTS (0–60, yarım değerler olabilir); boş bırakılabilir.</summary>
    public void KredileriGuncelle(decimal? kredi, decimal? akts)
    {
        foreach (var (ad, deger) in new[] { ("Kredi", kredi), ("AKTS", akts) })
        {
            if (deger is < 0 or > KrediEnBuyuk)
            {
                throw new IsKuraliHatasi($"{ad} 0 ile {KrediEnBuyuk} arasında olmalıdır.");
            }
        }

        Kredi = kredi;
        Akts = akts;
    }

    public bool EgitmenMi(Guid kullaniciId) => _egitmenler.Any(e => e.KullaniciId == kullaniciId);

    public void EgitmenEkle(Guid kullaniciId)
    {
        if (!EgitmenMi(kullaniciId))
        {
            _egitmenler.Add(new DersEgitmen(Id, kullaniciId));
        }
    }

    /// <summary>Bölüm başkanı eğitmeni dersten çıkarır; dersin en az bir eğitmeni kalmalıdır.</summary>
    public void EgitmenCikar(Guid kullaniciId)
    {
        var egitmen = _egitmenler.FirstOrDefault(e => e.KullaniciId == kullaniciId)
            ?? throw new IsKuraliHatasi("Kullanıcı bu dersin eğitmeni değil.");
        if (_egitmenler.Count == 1)
        {
            throw new IsKuraliHatasi("Dersin en az bir eğitmeni olmalıdır; önce başka bir eğitmen atayın.");
        }

        _egitmenler.Remove(egitmen);
    }

    public bool YardimciMi(Guid kullaniciId) => _yardimcilar.Any(y => y.KullaniciId == kullaniciId);

    /// <summary>Eğitmen ya da yardımcı: derste sınav işlemleri yapabilir.</summary>
    public bool ErisebilirMi(Guid kullaniciId) => EgitmenMi(kullaniciId) || YardimciMi(kullaniciId);

    public void YardimciEkle(Guid kullaniciId, Guid atayanId, DateTimeOffset zaman)
    {
        if (EgitmenMi(kullaniciId))
        {
            throw new IsKuraliHatasi("Dersin eğitmeni aynı derste yardımcı olarak atanamaz.");
        }

        if (YardimciMi(kullaniciId))
        {
            throw new IsKuraliHatasi("Bu kişi zaten dersin yardımcısı.");
        }

        _yardimcilar.Add(new DersYardimci(Id, kullaniciId, atayanId, zaman));
    }

    public void YardimciCikar(Guid kullaniciId)
    {
        var y = _yardimcilar.FirstOrDefault(x => x.KullaniciId == kullaniciId)
            ?? throw new IsKuraliHatasi("Bu kişi dersin yardımcısı değil.");
        _yardimcilar.Remove(y);
    }

    private static string AdDogrula(string? ad)
    {
        var temizAd = ad?.Trim() ?? string.Empty;
        if (temizAd.Length == 0)
        {
            throw new IsKuraliHatasi("Ders adı boş olamaz.");
        }

        if (temizAd.Length > AdEnUzun)
        {
            throw new IsKuraliHatasi($"Ders adı en fazla {AdEnUzun} karakter olabilir.");
        }

        return temizAd;
    }

    private static void BilgileriDogrula(OgretimTuru? ogretimTuru, int? sinif)
    {
        if (sinif is < SinifEnKucuk or > SinifEnBuyuk)
        {
            throw new IsKuraliHatasi($"Sınıf {SinifEnKucuk} ile {SinifEnBuyuk} arasında olmalıdır.");
        }

        if (ogretimTuru is not null && !Enum.IsDefined(ogretimTuru.Value))
        {
            throw new IsKuraliHatasi("Öğretim türü geçersiz.");
        }
    }
}
