using System.Globalization;

namespace Sds.Domain.Puanlama;

/// <summary>
/// Açık uçlu sınavda öğrencinin puan kaydı (GEREKSINIMLER §8, §7.6 son kısım). Hocanın listesinden ya da elle gelir.
/// </summary>
/// <param name="SoruPuanlari">S1..Sn sütunları (boş hücre = <c>null</c>); listede soru sütunu yoksa <c>null</c>.</param>
/// <param name="SinavNotu">Dosyadaki SINAVNOTU (ya da elle girilen toplam); boşsa <c>null</c>.</param>
public record AcikUcluPuan(IReadOnlyList<decimal?>? SoruPuanlari, decimal? SinavNotu)
{
    /// <summary>En az bir soru puanı dolu: ham puan soru puanlarının toplamıdır, soru bazlı analiz yapılır.</summary>
    public bool SoruBazli => SoruPuanlari?.Any(p => p is not null) == true;

    /// <summary>
    /// Ham puanın yuvarlanmamış hali: soru bazlıysa soru puanlarının toplamı (boş soru 0), değilse SINAVNOTU.
    /// İkisi de boşsa <c>null</c>: öğrenci sınava girmemiştir.
    /// </summary>
    public decimal? Toplam => SoruBazli ? SoruPuanlari!.Sum(p => p ?? 0) : SinavNotu;

    public bool Girdi => Toplam is not null;
}

/// <summary>
/// Açık uçlu puanların kuralları (karar verildi):
/// <list type="bullet">
/// <item>SINAVNOTU ve S sütunlarının hepsi boşsa öğrenci "Girmedi" (−1); 0 yazıyorsa girmiş ve 0 almıştır. "G", "GR", "GİRMEDİ", "-" boş sayılır (okuyucuda).</item>
/// <item>Soru puanları varsa ham puan = soru puanlarının toplamı; SINAVNOTU da doluysa ve toplamla uyuşmuyorsa uyarı verilir.</item>
/// <item>Hiçbir soru puanı sorunun tam puanını, toplam maksimum puanı aşamaz; negatif olamaz (hata).</item>
/// <item>Ondalıklı puanlar kabul edilir; toplam <see cref="Sinavlar.PuanYuvarlama"/> ile tam sayıya yuvarlanır.</item>
/// </list>
/// </summary>
public static class AcikUcluPuanKurali
{
    /// <summary>
    /// Soru puanının üst sınırı: tam puanın 2 haneye yukarı yuvarlanmışı. Dinamik dağıtımda tam puan 100/3 = 33,333... gibi sonsuz
    /// ondalık olabilir; hocanın yazdığı 33,33 ya da 33,34 tam puan sayılır.
    /// </summary>
    public static decimal UstSinir(decimal tamPuan) => Math.Ceiling(Math.Round(tamPuan, 6) * 100) / 100;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Kaydı engelleyen hatalar (Türkçe, satır numarası çağıranda); boş liste = geçerli.</summary>
    /// <param name="soruTamPuanlari">Sınavın soru tam puanları p(s); uzunluğu soru sayısıdır.</param>
    public static IReadOnlyList<string> Hatalar(AcikUcluPuan puan, IReadOnlyList<decimal> soruTamPuanlari, decimal maksPuan)
    {
        var hatalar = new List<string>();
        if (puan.SoruBazli)
        {
            var sorular = puan.SoruPuanlari!;
            if (sorular.Count != soruTamPuanlari.Count)
            {
                hatalar.Add($"Listede {sorular.Count} soru puanı var, sınav {soruTamPuanlari.Count} soruluk.");
                return hatalar;
            }

            for (var i = 0; i < sorular.Count; i++)
            {
                if (sorular[i] is not { } s)
                {
                    continue;
                }

                if (s < 0)
                {
                    hatalar.Add($"S{i + 1} puanı negatif olamaz ({Yaz(s)}).");
                }
                else if (s > UstSinir(soruTamPuanlari[i]))
                {
                    hatalar.Add($"S{i + 1} puanı ({Yaz(s)}) sorunun tam puanını ({Yaz(soruTamPuanlari[i])}) aşıyor.");
                }
            }
        }

        if (puan.Toplam is { } toplam)
        {
            if (toplam < 0)
            {
                hatalar.Add($"Puan negatif olamaz ({Yaz(toplam)}).");
            }
            else if (Math.Round(toplam, 6) > maksPuan)
            {
                hatalar.Add($"Toplam puan ({Yaz(toplam)}) maksimum puanı ({Yaz(maksPuan)}) aşıyor.");
            }
        }

        return hatalar;
    }

    /// <summary>Soru puanlarının toplamı dosyadaki SINAVNOTU ile uyuşmuyorsa uyarı (soru puanlarının toplamı kullanılır).</summary>
    public static string? UyusmazlikUyarisi(AcikUcluPuan puan) =>
        puan is { SoruBazli: true, SinavNotu: { } notu, Toplam: { } toplam } && notu != toplam
            ? $"SINAVNOTU ({Yaz(notu)}) soru puanlarının toplamıyla ({Yaz(toplam)}) uyuşmuyor; soru puanlarının toplamı kullanıldı."
            : null;

    private static string Yaz(decimal d) => (d == Math.Round(d, 2) ? d : Math.Round(d, 2)).ToString("0.##", Turkce);
}
