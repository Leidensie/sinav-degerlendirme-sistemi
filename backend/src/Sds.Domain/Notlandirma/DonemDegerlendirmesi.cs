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
/// (<see cref="KurallariGuncelle"/>). Notlar kopyalanmaz, sınavlardan okunur.
/// </summary>
public class DonemDegerlendirmesi
{
    public Guid Id { get; private set; }
    public Guid DersId { get; private set; }
    public DonemKurallari Kurallar { get; private set; } = null!;

    /// <summary>Kuralların kopyalandığı an.</summary>
    public DateTimeOffset KuralTarihi { get; private set; }

    public Guid KuralKopyalayanId { get; private set; }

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
