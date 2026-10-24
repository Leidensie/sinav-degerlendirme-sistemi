namespace Sds.Domain.Puanlama;

/// <summary>
/// Not düzenleme özet istatistikleri (GEREKSINIMLER §7.4). Yalnızca sınava girenlerin puanları verilir; girmeyenler yalnız
/// <see cref="Toplam"/>'da sayılır. Standart sapma örneklem standart sapmasıdır (n−1; Excel STDSAPMA / STDEV.S, karar verildi);
/// tek öğrenci girdiyse 0. Kimse girmediyse değerler boştur.
/// </summary>
public record OzetIstatistik(int Toplam, int Giren, decimal? Ortalama, decimal? Medyan, decimal? StdSapma, decimal? EnYuksek, decimal? EnDusuk)
{
    public static OzetIstatistik Hesapla(int toplam, IReadOnlyCollection<decimal> girenlerinPuanlari)
    {
        var n = girenlerinPuanlari.Count;
        if (n == 0)
        {
            return new OzetIstatistik(toplam, 0, null, null, null, null, null);
        }

        var sirali = girenlerinPuanlari.Order().ToList();
        var ortalama = sirali.Sum() / n;
        var medyan = n % 2 == 1 ? sirali[n / 2] : (sirali[(n / 2) - 1] + sirali[n / 2]) / 2;
        var kareler = sirali.Sum(p => (p - ortalama) * (p - ortalama));
        var stdSapma = n == 1 ? 0 : (decimal)Math.Sqrt((double)(kareler / (n - 1)));

        return new OzetIstatistik(toplam, n, ortalama, medyan, stdSapma, sirali[^1], sirali[0]);
    }
}
