using System.Text;
using System.Text.RegularExpressions;
using Sds.Domain.Sinavlar;

namespace Sds.Application.YapayZeka;

/// <summary>Bir kitapçık sorusunun metinden bulunan kesin karşılığı.</summary>
/// <param name="ASoruNo">Soru kökü A'da tek bir soruyla birebir aynıysa (ve o kök kitapçıkta da tekse) o soru; değilse boş.</param>
/// <param name="SikEslemesi">Şıklar birebir aynı metinlerse A'daki adları ("CABD"); sıra aynıysa boş.</param>
/// <param name="SikKesin">Şıkların tümü A'daki şıklarla tek tek eşlendiyse.</param>
public record MetinEslemesi(int KitapcikSoruNo, int? ASoruNo, string? SikEslemesi, bool SikKesin)
{
    /// <summary>Soru da şıklar da kesin: bu soru için yapay zekaya gerek yok.</summary>
    public bool Tam => ASoruNo is not null && SikKesin;
}

/// <summary>
/// Kitapçık eşlemesinin (§8b) kesin kısmı: onaylı soru metinleri birebir aynıysa eşleme metinden yapılır, yapay zeka yalnız
/// kalan sorular için önerir. Gerçek denemede model 25 sorunun 3'ünde iki şıkkın yerini karıştırdı; aynı metinde bu olmaz.
/// Karşılaştırmada büyük/küçük harf ve boşluk farkı önemsenmez.
/// </summary>
public static partial class MetinEslestirici
{
    public const string KesinGerekce = "Soru ve şık metinleri birebir aynı.";
    public const string SoruKesinGerekce = "Soru kökü birebir aynı; şıklar tam eşleşmedi, şık eşlemesini denetleyin.";

    public static IReadOnlyList<MetinEslemesi> Esle(IReadOnlyList<SoruMetni> a, IReadOnlyList<SoruMetni> kitapcik)
    {
        var aKokleri = a.Where(s => !s.Okunamadi).GroupBy(s => Normal(s.Metin)).ToDictionary(g => g.Key, g => g.ToList());
        var kKokSayisi = kitapcik.Where(s => !s.Okunamadi).GroupBy(s => Normal(s.Metin)).ToDictionary(g => g.Key, g => g.Count());

        return kitapcik.OrderBy(s => s.SoruNo).Select(k =>
        {
            var kok = Normal(k.Metin);
            if (k.Okunamadi || kok.Length == 0 || kKokSayisi[kok] != 1 || !aKokleri.TryGetValue(kok, out var adaylar) || adaylar.Count != 1)
            {
                return new MetinEslemesi(k.SoruNo, null, null, false);
            }

            var karsilik = adaylar[0];
            var sik = SikEslemesi(karsilik.Secenekler, k.Secenekler);
            return new MetinEslemesi(k.SoruNo, karsilik.SoruNo, sik.Esleme, sik.Kesin);
        }).ToList();
    }

    /// <summary>Kesin sonuçlar önerinin üstüne yazılır. Soru kesin ama öneri başka bir A sorusunu gösteriyorsa önerinin şık eşlemesi atılır.</summary>
    public static IReadOnlyList<SoruEslemeOnerisi> Birlestir(IReadOnlyList<MetinEslemesi> kesin, IEnumerable<SoruEslemeOnerisi> oneriler)
    {
        var oneri = oneriler.GroupBy(o => o.KitapcikSoruNo).ToDictionary(g => g.Key, g => g.First());
        return kesin.Select(k =>
        {
            var o = oneri.GetValueOrDefault(k.KitapcikSoruNo);
            if (k.Tam)
            {
                return new SoruEslemeOnerisi(k.KitapcikSoruNo, k.ASoruNo, k.SikEslemesi, KesinGerekce);
            }

            if (k.ASoruNo is { } aNo)
            {
                return o is not null && o.ASoruNo == aNo
                    ? o
                    : new SoruEslemeOnerisi(k.KitapcikSoruNo, aNo, null, SoruKesinGerekce);
            }

            return o ?? new SoruEslemeOnerisi(k.KitapcikSoruNo, null, null, null);
        }).ToList();
    }

    private static (string? Esleme, bool Kesin) SikEslemesi(IReadOnlyDictionary<string, string> aSiklari, IReadOnlyDictionary<string, string> kSiklari)
    {
        if (kSiklari.Count < 2 || kSiklari.Count != aSiklari.Count)
        {
            return (null, false);
        }

        var aMetinden = aSiklari.GroupBy(p => Normal(p.Value)).ToDictionary(g => g.Key, g => g.Select(p => p.Key).ToList());
        var harfler = new StringBuilder();
        foreach (var (_, metin) in kSiklari.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (!aMetinden.TryGetValue(Normal(metin), out var adlar) || adlar.Count != 1)
            {
                return (null, false);
            }

            harfler.Append(adlar[0]);
        }

        var esleme = harfler.ToString();
        if (esleme.Distinct().Count() != esleme.Length)
        {
            return (null, false);
        }

        var ayniSira = esleme.SequenceEqual(kSiklari.Keys.Order(StringComparer.Ordinal).SelectMany(k => k));
        return (ayniSira ? null : esleme, true);
    }

    private static string Normal(string? metin) =>
        Bosluk().Replace((metin ?? string.Empty).Normalize(NormalizationForm.FormKC), " ").Trim().ToLowerInvariant();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Bosluk();
}
