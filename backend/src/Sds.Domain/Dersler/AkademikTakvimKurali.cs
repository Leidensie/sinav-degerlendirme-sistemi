namespace Sds.Domain.Dersler;

/// <summary>
/// Bugünün hangi akademik yıl ve döneme düştüğünü ve ders panosundaki yıl seçicinin seçeneklerini belirler.
/// Varsayılan: Eylül–Ocak Güz, Şubat–Ağustos Bahar; akademik yıl Eylül'de başlar.
/// </summary>
/// <param name="YilBaslangicAyi">Akademik yılın ve Güz döneminin başladığı ay.</param>
/// <param name="BaharBaslangicAyi">Bahar döneminin başladığı ay (yıl başlangıç ayından önce olmalı).</param>
/// <param name="GosterilecekGecmisYil">Seçicide, kayıt olmasa da gösterilen geçmiş yıl sayısı.</param>
public sealed record AkademikTakvimKurali(int YilBaslangicAyi, int BaharBaslangicAyi, int GosterilecekGecmisYil)
{
    public static AkademikTakvimKurali Varsayilan { get; } = new(9, 2, 4);

    public (AkademikYil Yil, Donem Donem) Guncel(DateOnly tarih)
    {
        var yil = tarih.Month >= YilBaslangicAyi ? new AkademikYil(tarih.Year) : new AkademikYil(tarih.Year - 1);
        var donem = tarih.Month >= YilBaslangicAyi || tarih.Month < BaharBaslangicAyi ? Donem.Guz : Donem.Bahar;
        return (yil, donem);
    }

    /// <summary>Güncel yıl, ondan önceki <see cref="GosterilecekGecmisYil"/> yıl ve kayıtlı tüm yıllar; yeniden eskiye, tekrarsız.</summary>
    public IReadOnlyList<AkademikYil> YilSecenekleri(AkademikYil guncel, IEnumerable<AkademikYil> kayitliYillar) =>
        Enumerable.Range(0, GosterilecekGecmisYil + 1)
            .Select(i => new AkademikYil(guncel.BaslangicYili - i))
            .Concat(kayitliYillar)
            .Distinct()
            .OrderDescending()
            .ToList();
}
