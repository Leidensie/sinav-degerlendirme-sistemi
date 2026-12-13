using System.Globalization;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace Sds.Infrastructure.Bologna;

/// <summary>Bologna sitesindeki bir program ("Teknoloji Fakültesi / Bilgisayar Mühendisliği / Bilgisayar Mühendisliği (Lisans)").</summary>
/// <param name="Kod">Adreslerde geçen program kodu ("teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans").</param>
public record BolognaProgrami(string Fakulte, string Bolum, string Program, string Kod);

/// <summary>Programın "Dersler" sayfasındaki bir satır.</summary>
/// <param name="AyrintiId">Ders ayrıntısının kimliği (<c>/Home/IDersAyrinti?id=</c>).</param>
public record BolognaDersSatiri(int Yariyil, string Kod, string Ad, decimal? Akts, bool Secmeli, string? Koordinator, string? AyrintiId);

/// <summary>Bir dersin ayrıntısı (ders ayrıntısı penceresi).</summary>
/// <param name="Hocalar">(Öğretim üye tipi, unvanlı ad): "Öğretim Elemanı" ya da "Koordinatör".</param>
public record BolognaDersAyrintisi(
    string? Kod, int? Yariyil, int? Teorik, int? Uygulama, decimal? Akts,
    IReadOnlyList<(string Tip, string Ad)> Hocalar,
    IReadOnlyList<(int Sira, string Metin)> Ciktilar);

/// <summary>
/// Selçuk Üniversitesi Bologna (Bilgi Paketi) sitesinin herkese açık sayfalarının ayrıştırılması (bologna.selcuk.edu.tr, Aralık 2026 biçimi):
/// birim listesi (<c>/tr/partialBirimListele/?id=lisans</c>), program dersleri (<c>/tr/Dersler/{program}</c>) ve ders ayrıntısı
/// (<c>/Home/IDersAyrinti?id=..&amp;lang=tr&amp;programId=..</c>). Site biçimi değişirse yalnız bu sınıf değişir.
/// </summary>
public static partial class BolognaSayfalari
{
    public static IReadOnlyList<BolognaProgrami> Programlar(string html)
    {
        var belge = new HtmlParser().ParseDocument(html);
        var sonuc = new List<BolognaProgrami>();
        foreach (var a in belge.QuerySelectorAll("a[href]"))
        {
            var m = DerslerAdresi().Match(a.GetAttribute("href") ?? string.Empty);
            if (!m.Success || sonuc.Any(p => p.Kod == m.Groups[1].Value))
            {
                continue;
            }

            // İç içe liste: program › bölüm › fakülte; her düzeyin adı kendi "dd-handle" kutusundaki <text>'te.
            var adlar = a.Ancestors<IElement>()
                .Where(e => e.LocalName == "li" && e.ClassList.Contains("dd-item"))
                .Select(li => li.Children.FirstOrDefault(c => c.ClassList.Contains("dd-handle"))?.QuerySelector("text")?.TextContent)
                .Select(Sade)
                .Where(s => s.Length > 0)
                .ToList();
            if (adlar.Count >= 3)
            {
                sonuc.Add(new BolognaProgrami(adlar[2], adlar[1], adlar[0], m.Groups[1].Value));
            }
        }

        return sonuc;
    }

    public static IReadOnlyList<BolognaDersSatiri> Dersler(string html)
    {
        var belge = new HtmlParser().ParseDocument(html);
        var sonuc = new List<BolognaDersSatiri>();
        foreach (var tablo in belge.QuerySelectorAll("table"))
        {
            var baslik = Sade(tablo.QuerySelector("thead th[colspan]")?.TextContent);
            var donem = DonemBasligi().Match(baslik);
            if (!donem.Success)
            {
                continue;
            }

            var yariyil = int.Parse(donem.Groups[1].Value, CultureInfo.InvariantCulture);
            foreach (var satir in tablo.QuerySelectorAll("tbody > tr"))
            {
                var h = satir.Children.Where(c => c.LocalName == "td").ToList();
                if (h.Count < 5)
                {
                    continue;
                }

                var kod = Sade(h[0].TextContent);
                var ad = Sade(h[1].TextContent);
                if (kod.Length == 0 || ad.Length == 0)
                {
                    continue;
                }

                var id = h[1].QuerySelector("a[onclick]")?.GetAttribute("onclick") is { } onclick && AyrintiCagrisi().Match(onclick) is { Success: true } x
                    ? x.Groups[1].Value
                    : null;
                var tur = Sade(h[3].TextContent);
                var koordinator = Sade(h[4].TextContent);
                sonuc.Add(new BolognaDersSatiri(
                    yariyil, kod, ad, Sayi(h[2].TextContent), tur.Contains("Seçmeli", StringComparison.OrdinalIgnoreCase),
                    koordinator.Length == 0 ? null : koordinator, id));
            }
        }

        return sonuc;
    }

    public static BolognaDersAyrintisi Ayrinti(string html)
    {
        var belge = new HtmlParser().ParseDocument(html);

        // Başlık tablosu: Dönem | Dersin Kodu | Teorik / Uygulama | AKTS (her değer bir span.arrowed-right'ta).
        var ust = belge.QuerySelectorAll("span.arrowed-right").Select(s => Sade(s.TextContent)).ToList();
        int? teorik = null, uygulama = null;
        if (ust.Count >= 3 && SaatAyraci().Match(ust[2]) is { Success: true } saat)
        {
            teorik = int.Parse(saat.Groups[1].Value, CultureInfo.InvariantCulture);
            uygulama = int.Parse(saat.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        var hocalar = Tablo(belge, "DERS ÖĞRETİM ÜYELERİ")
            .Where(h => h.Count >= 2 && h[1].Length > 0)
            .Select(h => (h[0], h[1]))
            .ToList();

        var ciktilar = new List<(int, string)>();
        foreach (var h in Tablo(belge, "DERS ÖĞRENİM ÇIKTILARI"))
        {
            if (h.Count >= 2 && CiktiNo().Match(h[0]) is { Success: true } no && h[1].Length > 0)
            {
                ciktilar.Add((int.Parse(no.Groups[1].Value, CultureInfo.InvariantCulture), h[1]));
            }
        }

        return new BolognaDersAyrintisi(
            ust.ElementAtOrDefault(1) is { Length: > 0 } kod ? kod : null,
            ust.Count >= 1 && int.TryParse(ust[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var y) ? y : null,
            teorik, uygulama, ust.Count >= 4 ? Sayi(ust[3]) : null, hocalar, ciktilar);
    }

    /// <summary>Başlığı (ilk th) tam olarak <paramref name="baslik"/> olan tablonun gövde satırları (hücre metinleri).</summary>
    private static IEnumerable<List<string>> Tablo(IDocument belge, string baslik) =>
        belge.QuerySelectorAll("table")
            .Where(t => string.Equals(Sade(t.QuerySelector("thead th")?.TextContent), baslik, StringComparison.Ordinal))
            .Take(1)
            .SelectMany(t => t.QuerySelectorAll("tbody > tr"))
            .Select(tr => tr.Children.Where(c => c.LocalName == "td").Select(c => Sade(c.TextContent)).ToList());

    private static decimal? Sayi(string? metin) =>
        decimal.TryParse(Sade(metin).Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : null;

    /// <summary>Boşlukları sadeleştirir (satır sonu, çift boşluk, &amp;nbsp;).</summary>
    public static string Sade(string? metin) => Bosluklar().Replace(metin ?? string.Empty, " ").Trim();

    [GeneratedRegex(@"/Dersler/([A-Za-z0-9_\-]+)")]
    private static partial Regex DerslerAdresi();

    [GeneratedRegex(@"^Dönem\s+(\d{1,2})$")]
    private static partial Regex DonemBasligi();

    [GeneratedRegex(@"sDgetir\('(\d+)'\)")]
    private static partial Regex AyrintiCagrisi();

    [GeneratedRegex(@"^(\d+)\s*/\s*(\d+)$")]
    private static partial Regex SaatAyraci();

    [GeneratedRegex(@"(\d+)\s*$")]
    private static partial Regex CiktiNo();

    [GeneratedRegex(@"[\s ]+")]
    private static partial Regex Bosluklar();
}
