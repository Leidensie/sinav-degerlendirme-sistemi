namespace Sds.Domain.Sinavlar;

/// <summary>
/// Puan yuvarlamanın yapıldığı tek yer (karar verildi): soru puanları ondalıklı tutulur (dinamik dağıtımda 100/30 = 3,33...);
/// öğrencinin sınav puanı ve dönem ağırlıklı ortalaması en yakın tam sayıya, yarım yukarı yuvarlanır (72,5 → 73).
/// Harf notu yuvarlanmış değere göre verilir.
/// </summary>
public static class PuanYuvarlama
{
    /// <summary>
    /// Önce 6 haneye yuvarlanır: dinamik puanlar 100/30 gibi sonsuz ondalık olduğu için toplam 49,99999...
    /// çıkabilir; bu ara adım hesaplama artığını siler, gerçek bir puan farkını (en az 0,01) değiştirmez.
    /// </summary>
    private const int ArtikHanesi = 6;

    public static decimal TamSayiya(decimal puan) =>
        Math.Round(Math.Round(puan, ArtikHanesi, MidpointRounding.AwayFromZero), 0, MidpointRounding.AwayFromZero);

    /// <summary>Arayüzde gösterim için 2 hane (3,3333 → 3,33).</summary>
    public static decimal Gosterim(decimal puan) => Math.Round(puan, 2, MidpointRounding.AwayFromZero);
}
