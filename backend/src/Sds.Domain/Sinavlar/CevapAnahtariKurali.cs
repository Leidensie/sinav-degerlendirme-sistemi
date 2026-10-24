using System.Globalization;

namespace Sds.Domain.Sinavlar;

/// <summary>Bir kitapçığın anahtarı: her soru için doğru şıklar (<c>"A"</c>, <c>"CD"</c>, girilmemişse boş) ve puanı.</summary>
/// <param name="KaynakSatirNo">"Optikten seç" ile seçilen optik satırı; bu satır öğrenci sayılmaz.</param>
public record KitapcikGirdisi(string Kitapcik, int? KaynakSatirNo, IReadOnlyList<string> Cevaplar, IReadOnlyList<decimal> Puanlar);

/// <summary>Adım 2'nin tamamı (GEREKSINIMLER §7.2).</summary>
public record CevapAnahtariGirdisi(
    decimal MaksPuan,
    int SoruSayisi,
    int KitapcikSayisi,
    bool DinamikPuan,
    bool CokluDogru,
    IReadOnlyList<KitapcikGirdisi> Kitapciklar);

/// <summary>
/// Cevap anahtarı kuralları (GEREKSINIMLER §7.2). İki düzey vardır: <see cref="YapiyiDenetle"/> taslağın kaydedilebilmesi
/// için (eksik anahtar olabilir), <see cref="TamamlanmaHatalari"/> adımın tamamlanabilmesi için.
/// İptal edilen soru birden fazla (ya da tüm) şıkkın doğru kabul edilmesiyle ifade edilir.
/// </summary>
public static class CevapAnahtariKurali
{
    public const decimal VarsayilanMaksPuan = 100;
    public const decimal MaksPuanEnFazla = 1000;
    public const int SoruSayisiEnFazla = 200;

    /// <summary>Elle girilen soru puanı en fazla bu kadar ondalık hane içerebilir.</summary>
    public const int PuanOndalikHanesi = 2;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static bool GecerliSik(char c) => c is >= 'A' and <= 'E' or >= 'a' and <= 'e';

    /// <summary>Şıkları büyük harfe çevirir, tekrarları atar ve sıralar (<c>"dc"</c> → <c>"CD"</c>).</summary>
    /// <exception cref="IsKuraliHatasi">A–E dışında bir karakter varsa.</exception>
    public static string Normallestir(string? siklar)
    {
        var temiz = (siklar ?? string.Empty).Where(c => !char.IsWhiteSpace(c)).ToList();
        if (temiz.Any(c => !GecerliSik(c)))
        {
            throw new IsKuraliHatasi($"Geçersiz şık ('{siklar}'); yalnızca A–E kullanılabilir.");
        }

        return new string(temiz.Select(char.ToUpperInvariant).Distinct().Order().ToArray());
    }

    /// <summary>"Puanları Dinamik Dağıt": maksimum puan sorulara eşit bölünür (yuvarlanmaz, bkz. <see cref="PuanYuvarlama"/>).</summary>
    public static IReadOnlyList<decimal> DinamikPuanlar(decimal maksPuan, int soruSayisi) =>
        Enumerable.Repeat(maksPuan / soruSayisi, soruSayisi).ToList();

    /// <summary>Taslağın kaydedilebilmesi için gereken yapı; normalleştirilmiş (puanları dinamikse hesaplanmış) girdiyi döner.</summary>
    /// <exception cref="IsKuraliHatasi">Yapı bozuksa.</exception>
    public static CevapAnahtariGirdisi YapiyiDenetle(CevapAnahtariGirdisi g)
    {
        if (g.MaksPuan <= 0 || g.MaksPuan > MaksPuanEnFazla)
        {
            throw new IsKuraliHatasi($"Maksimum puan 0'dan büyük ve en fazla {MaksPuanEnFazla} olmalıdır.");
        }

        if (g.SoruSayisi is < 1 or > SoruSayisiEnFazla)
        {
            throw new IsKuraliHatasi($"Soru sayısı 1 ile {SoruSayisiEnFazla} arasında olmalıdır.");
        }

        var harfler = Kitapciklar.Harfler(g.KitapcikSayisi);
        if (!g.Kitapciklar.Select(k => k.Kitapcik).SequenceEqual(harfler))
        {
            throw new IsKuraliHatasi($"Kitapçıklar {string.Join(", ", harfler)} olmalıdır.");
        }

        var kaynaklar = g.Kitapciklar.Where(k => k.KaynakSatirNo is not null).Select(k => k.KaynakSatirNo).ToList();
        if (kaynaklar.Count != kaynaklar.Distinct().Count())
        {
            throw new IsKuraliHatasi("Aynı optik satırı iki kitapçığın anahtarı olamaz.");
        }

        var dinamik = DinamikPuanlar(g.MaksPuan, g.SoruSayisi);
        var kitapciklar = g.Kitapciklar.Select(k =>
        {
            if (k.Cevaplar.Count != g.SoruSayisi)
            {
                throw new IsKuraliHatasi($"{k.Kitapcik} kitapçığında {k.Cevaplar.Count} cevap var, soru sayısı {g.SoruSayisi}.");
            }

            IReadOnlyList<decimal> puanlar;
            if (g.DinamikPuan)
            {
                puanlar = dinamik;
            }
            else
            {
                if (k.Puanlar.Count != g.SoruSayisi)
                {
                    throw new IsKuraliHatasi($"{k.Kitapcik} kitapçığında {k.Puanlar.Count} soru puanı var, soru sayısı {g.SoruSayisi}.");
                }

                if (k.Puanlar.Any(p => p < 0 || p > g.MaksPuan || p != Math.Round(p, PuanOndalikHanesi)))
                {
                    throw new IsKuraliHatasi(
                        string.Create(Turkce, $"Soru puanları 0 ile {g.MaksPuan:0.##} arasında olmalı ve en fazla {PuanOndalikHanesi} ondalık hane içermelidir."));
                }

                puanlar = k.Puanlar;
            }

            return k with { Cevaplar = k.Cevaplar.Select(Normallestir).ToList(), Puanlar = puanlar.ToList() };
        }).ToList();

        return g with { Kitapciklar = kitapciklar };
    }

    /// <summary>Adımın tamamlanmasını engelleyen eksikler (Türkçe); boş liste = tamamlanabilir. Girdi <see cref="YapiyiDenetle"/>'den geçmiş olmalıdır.</summary>
    public static IReadOnlyList<string> TamamlanmaHatalari(CevapAnahtariGirdisi g)
    {
        var hatalar = new List<string>();
        foreach (var k in g.Kitapciklar)
        {
            var bos = Sorular(k.Cevaplar, c => c.Length == 0);
            if (bos.Count > 0)
            {
                hatalar.Add($"{k.Kitapcik} kitapçığında cevabı girilmemiş sorular var: {SoruListesi(bos)}.");
            }

            if (!g.CokluDogru)
            {
                var coklu = Sorular(k.Cevaplar, c => c.Length > 1);
                if (coklu.Count > 0)
                {
                    hatalar.Add(
                        $"{k.Kitapcik} kitapçığında birden fazla doğru şıkkı olan sorular var ({SoruListesi(coklu)}); " +
                        "\"Birden fazla şıkkı doğru kabul et\" seçeneğini açın ya da tek şık bırakın.");
                }
            }

            if (!g.DinamikPuan && k.Puanlar.Sum() != g.MaksPuan)
            {
                hatalar.Add(string.Create(Turkce,
                    $"{k.Kitapcik} kitapçığında soru puanlarının toplamı {k.Puanlar.Sum():0.##}; maksimum puana ({g.MaksPuan:0.##}) eşit olmalıdır."));
            }
        }

        return hatalar;
    }

    private static List<int> Sorular(IReadOnlyList<string> cevaplar, Func<string, bool> kosul) =>
        cevaplar.Select((c, i) => (c, No: i + 1)).Where(x => kosul(x.c)).Select(x => x.No).ToList();

    /// <summary>"3, 7, 12" (çok uzunsa ilk 10 ve "…").</summary>
    private static string SoruListesi(List<int> sorular) =>
        string.Join(", ", sorular.Take(10)) + (sorular.Count > 10 ? $" … (toplam {sorular.Count})" : string.Empty);
}
