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
        var temizAd = ad?.Trim() ?? string.Empty;
        if (temizAd.Length == 0)
        {
            throw new IsKuraliHatasi("Ders adı boş olamaz.");
        }

        if (temizAd.Length > AdEnUzun)
        {
            throw new IsKuraliHatasi($"Ders adı en fazla {AdEnUzun} karakter olabilir.");
        }

        if (sinif is < SinifEnKucuk or > SinifEnBuyuk)
        {
            throw new IsKuraliHatasi($"Sınıf {SinifEnKucuk} ile {SinifEnBuyuk} arasında olmalıdır.");
        }

        if (ogretimTuru is not null && !Enum.IsDefined(ogretimTuru.Value))
        {
            throw new IsKuraliHatasi("Öğretim türü geçersiz.");
        }

        Id = Guid.NewGuid();
        Kod = DersKodu.Dogrula(kod);
        Ad = temizAd;
        AkademikDonemId = akademikDonemId;
        OgretimTuru = ogretimTuru;
        Sinif = sinif;
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
        EgitmenEkle(olusturanId);
    }

    public bool EgitmenMi(Guid kullaniciId) => _egitmenler.Any(e => e.KullaniciId == kullaniciId);

    public void EgitmenEkle(Guid kullaniciId)
    {
        if (!EgitmenMi(kullaniciId))
        {
            _egitmenler.Add(new DersEgitmen(Id, kullaniciId));
        }
    }
}
