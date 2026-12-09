namespace Sds.Domain.Dersler;

public class Ders
{
    public const int AdEnUzun = 200;
    public const int SinifEnKucuk = 1;
    public const int SinifEnBuyuk = 6;

    private readonly List<DersEgitmen> _egitmenler = [];

    public Guid Id { get; private set; }

    /// <summary>Normalleştirilmiş ders kodu (<see cref="DersKodu"/>). Bir dönemde aynı kodla tek ders olur.</summary>
    public string Kod { get; private set; } = string.Empty;

    public string Ad { get; private set; } = string.Empty;
    public Guid AkademikDonemId { get; private set; }
    public AkademikDonem? AkademikDonem { get; private set; }
    public OgretimTuru? OgretimTuru { get; private set; }
    public int? Sinif { get; private set; }
    public Guid OlusturanId { get; private set; }
    public DateTimeOffset OlusturmaTarihi { get; private set; }
    public IReadOnlyCollection<DersEgitmen> Egitmenler => _egitmenler;

    private Ders()
    {
    }

    /// <summary>Yeni ders; oluşturan kişi dersin eğitmeni olur.</summary>
    public Ders(string kod, string ad, Guid akademikDonemId, OgretimTuru? ogretimTuru, int? sinif, Guid olusturanId, DateTimeOffset zaman)
    {
        Ad = AdDogrula(ad);
        BilgileriDogrula(ogretimTuru, sinif);

        Id = Guid.NewGuid();
        Kod = DersKodu.Dogrula(kod);
        AkademikDonemId = akademikDonemId;
        OgretimTuru = ogretimTuru;
        Sinif = sinif;
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
        EgitmenEkle(olusturanId);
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

    public bool EgitmenMi(Guid kullaniciId) => _egitmenler.Any(e => e.KullaniciId == kullaniciId);

    public void EgitmenEkle(Guid kullaniciId)
    {
        if (!EgitmenMi(kullaniciId))
        {
            _egitmenler.Add(new DersEgitmen(Id, kullaniciId));
        }
    }

    /// <summary>Yönetici eğitmeni dersten çıkarır; dersin en az bir eğitmeni kalmalıdır.</summary>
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
