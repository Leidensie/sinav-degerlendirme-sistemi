using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>Öğrencinin bir soruya cevabı, A kitapçığı soru numarasına çevrilmiş olarak.</summary>
/// <param name="SoruNo">A kitapçığına göre soru numarası.</param>
/// <param name="KitapcikSoruNo">Öğrencinin kendi kitapçığındaki soru numarası.</param>
/// <param name="Verilen">Verdiği cevap (A–E ya da <see cref="CevapKurali.Bos"/>).</param>
/// <param name="DogruSiklar">Kendi kitapçığının anahtarındaki doğru şık(lar).</param>
/// <param name="Puan">Sorunun kendi kitapçığındaki puanı.</param>
/// <param name="SikEslemesi">Kitapçığın bu sorudaki şık eşlemesi (<see cref="SikEslemeKurali"/>); A kitapçığında ya da girilmemişse boş.</param>
public record CevapAyrintisi(int SoruNo, int KitapcikSoruNo, char Verilen, string DogruSiklar, decimal Puan, string? SikEslemesi = null)
{
    /// <summary>Verilen cevabın A kitapçığındaki şık adı.</summary>
    public char AVerilen => SikEslemeKurali.Cevir(Verilen, SikEslemesi);

    /// <summary>Doğru şıkların A kitapçığındaki adları.</summary>
    public string ADogruSiklar => SikEslemeKurali.CevirSiklar(DogruSiklar, SikEslemesi);

    public bool Dogru => Verilen != CevapKurali.Bos && DogruSiklar.Contains(Verilen);

    public decimal Alinan => Dogru ? Puan : 0;

    public SoruPuani SoruPuani => new(SoruNo, Puan, Alinan);
}

/// <summary>
/// Kitapçık soru eşleştirmesi (GEREKSINIMLER §7.5): B (C, D) kitapçığındaki her sorunun A kitapçığındaki karşılığı. Eşleme bir
/// permütasyondur: <c>aSorulari[j - 1]</c>, kitapçığın j. sorusunun A numarasıdır. Analizler her zaman A numarasına göre yapılır.
/// </summary>
public static class KitapcikEslemeKurali
{
    /// <summary>Eşlemeyi denetler: uzunluğu soru sayısı kadar, her A numarası 1..n aralığında ve bir kez.</summary>
    public static IReadOnlyList<int> Denetle(string kitapcik, IReadOnlyList<int>? aSorulari, int soruSayisi)
    {
        if (aSorulari is null || aSorulari.Count != soruSayisi)
        {
            throw new IsKuraliHatasi($"{kitapcik} kitapçığının {soruSayisi} sorusunun hepsi için A kitapçığındaki karşılığı seçilmelidir. Tüm hücreleri doldurun.");
        }

        if (aSorulari.Any(s => s < 1 || s > soruSayisi))
        {
            throw new IsKuraliHatasi($"{kitapcik} kitapçığı eşleştirmesinde soru numaraları 1 ile {soruSayisi} arasında olmalıdır.");
        }

        var tekrar = aSorulari.GroupBy(s => s).Where(g => g.Count() > 1).Select(g => g.Key).Order().ToList();
        if (tekrar.Count > 0)
        {
            throw new IsKuraliHatasi(
                $"{kitapcik} kitapçığı eşleştirmesinde A kitapçığının {string.Join(", ", tekrar)}. sorusu birden fazla kez seçildi. Her A sorusu bir kez seçilebilir.");
        }

        return aSorulari.ToList();
    }

    /// <summary>
    /// Öğrencinin cevaplarını A numarasına çevirir. <paramref name="aSorulari"/> A kitapçığında (ya da tek kitapçıkta) boştur.
    /// Sonuç A soru numarasına göre sıralıdır.
    /// </summary>
    public static IReadOnlyList<CevapAyrintisi> ANumarasina(
        string cevaplar, IReadOnlyList<AnahtarSorusu> kendiAnahtari, IReadOnlyList<int>? aSorulari, IReadOnlyList<string?>? sikEslemeleri = null)
    {
        if (aSorulari is not null && aSorulari.Count != kendiAnahtari.Count)
        {
            throw new ArgumentException("Kitapçık eşlemesi anahtarla aynı uzunlukta olmalıdır.", nameof(aSorulari));
        }

        return kendiAnahtari
            .Select((s, j) => new CevapAyrintisi(
                aSorulari?[j] ?? s.SoruNo,
                s.SoruNo,
                j < cevaplar.Length ? cevaplar[j] : CevapKurali.Bos,
                s.DogruSiklar,
                s.Puan,
                sikEslemeleri is not null && j < sikEslemeleri.Count ? sikEslemeleri[j] : null))
            .OrderBy(c => c.SoruNo)
            .ToList();
    }

    /// <summary>Kitapçıktaki karşılığıyla A kitapçığındaki puanı farklı olan sorular (kaydı engellemez, uyarı olarak gösterilir).</summary>
    public static IReadOnlyList<(int KitapcikSoruNo, int ASoruNo)> PuanFarklari(
        IReadOnlyList<AnahtarSorusu> aAnahtari, IReadOnlyList<AnahtarSorusu> kitapcikAnahtari, IReadOnlyList<int> aSorulari) =>
        aSorulari
            .Select((a, j) => (KitapcikSoruNo: j + 1, ASoruNo: a))
            .Where(x => x.KitapcikSoruNo <= kitapcikAnahtari.Count && x.ASoruNo <= aAnahtari.Count
                && kitapcikAnahtari[x.KitapcikSoruNo - 1].Puan != aAnahtari[x.ASoruNo - 1].Puan)
            .ToList();
}
