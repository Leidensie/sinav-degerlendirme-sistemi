namespace Sds.Domain.Notlandirma;

/// <summary>Dönem değerlendirmesinde kullanılan kuralların kopyası (snapshot).</summary>
/// <param name="CiktiEsigi">Dönem çıktı başarısında "ulaşan öğrenci" eşiği (%).</param>
public record DonemKurallari(NotlandirmaYonetmeligi Yonetmelik, decimal CiktiEsigi)
{
    public IReadOnlyList<string> Dogrula()
    {
        var hatalar = Yonetmelik.Dogrula().ToList();
        if (CiktiEsigi is < 0 or > 100)
        {
            hatalar.Add("Çıktı eşiği 0 ile 100 arasında olmalıdır.");
        }

        return hatalar;
    }

    public bool AyniMi(DonemKurallari diger) => Yonetmelik.AyniMi(diger.Yonetmelik) && CiktiEsigi == diger.CiktiEsigi;
}

/// <summary>
/// Bir dersin dönem değerlendirme kaydı (ders başına bir tane). Değerlendirme ilk açıldığında o anki kurallar buraya kopyalanır
/// (GEREKSINIMLER §5); yönetici kuralları sonradan değiştirse de rapor değişmez. Hoca isterse "Güncel kurallarla yeniden hesapla"
/// (<see cref="KurallariGuncelle"/>). Notlar kopyalanmaz, sınavlardan okunur. Hocanın girdiği GANO'lar da burada tutulur.
/// </summary>
public class DonemDegerlendirmesi
{
    private readonly List<OgrenciGano> _ganolar = [];

    public Guid Id { get; private set; }
    public Guid DersId { get; private set; }
    public DonemKurallari Kurallar { get; private set; } = null!;

    /// <summary>Kuralların kopyalandığı an.</summary>
    public DateTimeOffset KuralTarihi { get; private set; }

    public Guid KuralKopyalayanId { get; private set; }

    public IReadOnlyCollection<OgrenciGano> Ganolar => _ganolar;

    private DonemDegerlendirmesi()
    {
    }

    public DonemDegerlendirmesi(Guid dersId, DonemKurallari kurallar, Guid kullaniciId, DateTimeOffset zaman)
    {
        Id = Guid.NewGuid();
        DersId = dersId;
        KurallariYaz(kurallar, kullaniciId, zaman);
    }

    public void KurallariGuncelle(DonemKurallari kurallar, Guid kullaniciId, DateTimeOffset zaman) => KurallariYaz(kurallar, kullaniciId, zaman);

    public IReadOnlyDictionary<string, decimal> GanoTablosu() => _ganolar.ToDictionary(g => g.OgrenciNo, g => g.Gano);

    /// <summary>GANO'ları yazar (boş değer siler). Değer 0–4 aralığında olmalı; 2 haneye yuvarlanır.</summary>
    public void GanoYaz(IReadOnlyCollection<(string OgrenciNo, decimal? Gano)> degerler, Guid kullaniciId, DateTimeOffset zaman)
    {
        foreach (var (no, gano) in degerler)
        {
            if (string.IsNullOrWhiteSpace(no))
            {
                throw new IsKuraliHatasi("Öğrenci numarası boş olamaz.");
            }

            if (gano is < 0 or > NotlandirmaYonetmeligi.GanoEnFazla)
            {
                throw new IsKuraliHatasi($"{no} numaralı öğrencinin GANO'su 0 ile 4 arasında olmalıdır.");
            }
        }

        foreach (var (no, gano) in degerler)
        {
            var temizNo = no.Trim();
            var mevcut = _ganolar.SingleOrDefault(g => g.OgrenciNo == temizNo);
            if (gano is not { } g)
            {
                if (mevcut is not null)
                {
                    _ganolar.Remove(mevcut);
                }

                continue;
            }

            var yuvarli = Math.Round(g, 2, MidpointRounding.AwayFromZero);
            if (mevcut is null)
            {
                _ganolar.Add(new OgrenciGano(Id, temizNo, yuvarli, kullaniciId, zaman));
            }
            else
            {
                mevcut.Guncelle(yuvarli, kullaniciId, zaman);
            }
        }
    }

    private void KurallariYaz(DonemKurallari kurallar, Guid kullaniciId, DateTimeOffset zaman)
    {
        var hatalar = kurallar.Dogrula();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        Kurallar = kurallar;
        KuralTarihi = zaman;
        KuralKopyalayanId = kullaniciId;
    }
}

/// <summary>Hocanın girdiği genel not ortalaması (DC şartlı geçme için; GANO bu sistemde bulunmaz).</summary>
public class OgrenciGano
{
    public Guid DegerlendirmeId { get; private set; }
    public string OgrenciNo { get; private set; } = string.Empty;
    public decimal Gano { get; private set; }
    public Guid KullaniciId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    private OgrenciGano()
    {
    }

    internal OgrenciGano(Guid degerlendirmeId, string ogrenciNo, decimal gano, Guid kullaniciId, DateTimeOffset tarih)
    {
        DegerlendirmeId = degerlendirmeId;
        OgrenciNo = ogrenciNo;
        Gano = gano;
        KullaniciId = kullaniciId;
        Tarih = tarih;
    }

    internal void Guncelle(decimal gano, Guid kullaniciId, DateTimeOffset tarih)
    {
        Gano = gano;
        KullaniciId = kullaniciId;
        Tarih = tarih;
    }
}
