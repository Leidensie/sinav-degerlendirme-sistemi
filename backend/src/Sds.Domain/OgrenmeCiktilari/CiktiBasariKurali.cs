namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>Öğrencinin bir sorudaki puanı, A kitapçığı soru numarasına göre (GEREKSINIMLER §7.6).</summary>
/// <param name="SoruNo">A kitapçığına göre soru numarası.</param>
/// <param name="Puan">Sorunun puanı p(s) (öğrencinin kendi kitapçığındaki karşılığı).</param>
/// <param name="Alinan">Öğrencinin aldığı puan a(i,s); çoktan seçmelide doğruysa p(s), değilse 0.</param>
public record SoruPuani(int SoruNo, decimal Puan, decimal Alinan);

/// <summary>Sınıfın bir çıktıdaki başarısı.</summary>
/// <param name="Ortalama">Çıktı başarı oranı (%): girenlerin öğrenci çıktı başarılarının ortalaması. Hesaplanamıyorsa boş.</param>
/// <param name="UlasanOrani">Öğrenci çıktı başarısı eşik ve üzerinde olanların yüzdesi. Hesaplanamıyorsa boş.</param>
/// <param name="OgrenciSayisi">Hesaba katılan öğrenci sayısı.</param>
/// <param name="UlasanSayisi">Eşiğe ulaşan öğrenci sayısı.</param>
public record CiktiBasarisi(decimal? Ortalama, decimal? UlasanOrani, int OgrenciSayisi, int UlasanSayisi);

/// <summary>
/// Öğrenme çıktısı başarı hesapları (GEREKSINIMLER §7.6, akreditasyon için kritik). Çıktının soru kümesi S, sorunun puanı p(s),
/// öğrencinin o sorudan aldığı puan a(i,s):
/// <list type="bullet">
/// <item>Öğrenci çıktı başarısı = Σ a(i,s) / Σ p(s) × 100 (s ∈ S).</item>
/// <item>Çıktı başarı oranı (sınıf) = sınava girenlerin öğrenci çıktı başarılarının ortalaması.</item>
/// <item>Çıktıya ulaşan öğrenci oranı = öğrenci çıktı başarısı ≥ eşik olanların yüzdesi.</item>
/// </list>
/// Değerler yuvarlanmaz (gösterimde yuvarlanır). Çıktıya soru bağlanmadıysa ya da soruların toplam puanı 0 ise başarı hesaplanamaz
/// ve boş döner; %0 gösterilmez. Çoktan seçmeli ve açık uçlu sınavlarda aynı kural kullanılır.
/// </summary>
public static class CiktiBasariKurali
{
    public const decimal VarsayilanEsik = 50;

    /// <summary>Öğrenci çıktı başarısı (%); <paramref name="sorular"/> öğrencinin tüm soru puanları (A numarasına göre).</summary>
    public static decimal? OgrenciBasarisi(IEnumerable<SoruPuani> sorular, IReadOnlySet<int> ciktiSorulari)
    {
        decimal alinan = 0, toplam = 0;
        foreach (var s in sorular.Where(s => ciktiSorulari.Contains(s.SoruNo)))
        {
            alinan += s.Alinan;
            toplam += s.Puan;
        }

        return toplam > 0 ? alinan / toplam * 100 : null;
    }

    /// <summary>Sınıf düzeyi; hesaplanamayan (boş) öğrenci başarıları katılmaz.</summary>
    public static CiktiBasarisi Sinif(IEnumerable<decimal?> ogrenciBasarilari, decimal esik)
    {
        var degerler = ogrenciBasarilari.OfType<decimal>().ToList();
        if (degerler.Count == 0)
        {
            return new CiktiBasarisi(null, null, 0, 0);
        }

        var ulasan = degerler.Count(d => d >= esik);
        return new CiktiBasarisi(degerler.Sum() / degerler.Count, (decimal)ulasan / degerler.Count * 100, degerler.Count, ulasan);
    }
}
