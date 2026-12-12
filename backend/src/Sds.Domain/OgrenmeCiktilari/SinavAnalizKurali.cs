using Sds.Domain.Optik;

namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>Analizde kullanılan eşikler; sınav tamamlanırken sınava snapshot olarak yazılır (yönetici sonradan değiştirse de rapor değişmez).</summary>
/// <param name="GecmeEsigi">Başarı oranı için geçme puanı (varsayılan 60, GEREKSINIMLER §9.1).</param>
/// <param name="CiktiEsigi">Çıktıya ulaşma eşiği, % (varsayılan 50, GEREKSINIMLER §7.6).</param>
public record AnalizKurallari(decimal GecmeEsigi, decimal CiktiEsigi)
{
    public static readonly AnalizKurallari Varsayilan = new(60, CiktiBasariKurali.VarsayilanEsik);

    public IReadOnlyList<string> Dogrula()
    {
        var hatalar = new List<string>();
        if (GecmeEsigi is < 0 or > 100)
        {
            hatalar.Add("Geçme eşiği 0 ile 100 arasında olmalıdır.");
        }

        if (CiktiEsigi is < 0 or > 100)
        {
            hatalar.Add("Çıktı eşiği 0 ile 100 arasında olmalıdır.");
        }

        return hatalar;
    }
}

/// <summary>Bir sorunun bir kitapçıktaki şık dağılımı; <see cref="Sayilar"/> A–E ve boş (<see cref="CevapKurali.Bos"/>) için.</summary>
public record KitapcikSikDagilimi(string Kitapcik, int KitapcikSoruNo, string DogruSiklar, int OgrenciSayisi, IReadOnlyDictionary<char, int> Sayilar);

/// <summary>A numarasına göre bir sorunun analizi.</summary>
/// <param name="DogruOrani">Doğru cevaplayanların yüzdesi; soru analizine katılan öğrenci yoksa boş.</param>
public record SoruAnalizi(int SoruNo, decimal Puan, int OgrenciSayisi, int DogruSayisi, decimal? DogruOrani, IReadOnlyList<KitapcikSikDagilimi> Siklar);

/// <summary>Sınav analiz raporunun saf hesapları (GEREKSINIMLER §9.1).</summary>
public static class SinavAnalizKurali
{
    public const int DagilimAraligi = 10;

    /// <summary>Başarı oranı = sınava girenler içinde geçme eşiği ve üzerinde puan alanların yüzdesi; kimse girmediyse boş.</summary>
    public static decimal? BasariOrani(IReadOnlyCollection<decimal> girenlerinPuanlari, decimal gecmeEsigi) =>
        girenlerinPuanlari.Count == 0 ? null : (decimal)girenlerinPuanlari.Count(p => p >= gecmeEsigi) / girenlerinPuanlari.Count * 100;

    /// <summary>
    /// 0–10, 10–20, ..., 90–100 aralıklarındaki öğrenci sayıları (maks. puana oranla). Alt sınır aralığa dahildir; 100 son aralıktadır.
    /// </summary>
    public static IReadOnlyList<int> PuanDagilimi(IEnumerable<decimal> puanlar, decimal maksPuan)
    {
        var sayilar = new int[DagilimAraligi];
        foreach (var p in puanlar)
        {
            var yuzde = maksPuan > 0 ? p / maksPuan * 100 : 0;
            sayilar[Math.Clamp((int)Math.Floor(yuzde / 10), 0, DagilimAraligi - 1)]++;
        }

        return sayilar;
    }

    /// <summary>
    /// Soru bazlı doğru oranı ve kitapçık bazında şık dağılımı. <paramref name="ogrenciler"/> her öğrencinin kitapçığı ve A numarasına çevrilmiş
    /// cevapları; <paramref name="puanlar"/> A kitapçığındaki soru puanları.
    /// </summary>
    public static IReadOnlyList<SoruAnalizi> Sorular(
        IReadOnlyList<decimal> puanlar, IReadOnlyCollection<(string Kitapcik, IReadOnlyList<CevapAyrintisi> Cevaplar)> ogrenciler)
    {
        return puanlar.Select((puan, i) =>
        {
            var soruNo = i + 1;
            var cevaplar = ogrenciler.Select(o => (o.Kitapcik, Cevap: o.Cevaplar.Single(c => c.SoruNo == soruNo))).ToList();
            var dogru = cevaplar.Count(c => c.Cevap.Dogru);
            var siklar = HepsiAAdinda(cevaplar)
                ? [ABirlesik(soruNo, cevaplar.Select(c => c.Cevap).ToList())]
                : cevaplar.GroupBy(c => c.Kitapcik).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
                {
                    var ilk = g.First().Cevap;
                    var sayilar = (CevapKurali.GecerliSiklar + CevapKurali.Bos).ToDictionary(s => s, s => g.Count(c => c.Cevap.Verilen == s));
                    return new KitapcikSikDagilimi(g.Key, ilk.KitapcikSoruNo, ilk.DogruSiklar, g.Count(), sayilar);
                }).ToList();
            return new SoruAnalizi(soruNo, puan, cevaplar.Count, dogru, cevaplar.Count == 0 ? null : (decimal)dogru / cevaplar.Count * 100, siklar);
        }).ToList();
    }

    /// <summary>
    /// Birden çok kitapçık var ve A dışındaki her kitapçığın bu sorudaki şık eşlemesi girilmişse dağılım A şık adlarıyla tek grupta birleşir (§8b).
    /// </summary>
    private static bool HepsiAAdinda(IReadOnlyList<(string Kitapcik, CevapAyrintisi Cevap)> cevaplar) =>
        cevaplar.Any(c => c.Kitapcik != "A") && cevaplar.All(c => c.Kitapcik == "A" || c.Cevap.SikEslemesi is not null);

    private static KitapcikSikDagilimi ABirlesik(int soruNo, IReadOnlyList<CevapAyrintisi> cevaplar)
    {
        var sayilar = (CevapKurali.GecerliSiklar + CevapKurali.Bos).ToDictionary(s => s, s => cevaplar.Count(c => c.AVerilen == s));
        var dogru = cevaplar.FirstOrDefault(c => c.SikEslemesi is null)?.DogruSiklar ?? cevaplar[0].ADogruSiklar;
        return new KitapcikSikDagilimi("A", soruNo, dogru, cevaplar.Count, sayilar);
    }
}
