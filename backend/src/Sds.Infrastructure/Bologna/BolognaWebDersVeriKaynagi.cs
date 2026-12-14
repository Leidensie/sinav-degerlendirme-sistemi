using System.Net;
using Microsoft.Extensions.Logging;
using Sds.Application.DersAktarimi;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;

namespace Sds.Infrastructure.Bologna;

/// <summary>Bologna sitesi ayarları (<c>Bologna__TemelAdres</c> ...).</summary>
public class BolognaAyarlari
{
    public const string VarsayilanAdres = "https://bologna.selcuk.edu.tr";

    public string TemelAdres { get; set; } = VarsayilanAdres;

    /// <summary>Siteye aynı anda gönderilen en fazla istek (siteyi yormamak için).</summary>
    public int EsZamanliIstek { get; set; } = 3;

    /// <summary>Tek bir isteğin zaman aşımı.</summary>
    public int ZamanAsimiSaniye { get; set; } = 20;

    /// <summary>Başarısız istek bir kez, bu kadar bekledikten sonra yeniden denenir.</summary>
    public TimeSpan YenidenDenemeBekleme { get; set; } = TimeSpan.FromSeconds(2);

    /// <summary>
    /// Bölüm kimliği → Bologna program kodu (örn. <c>Bologna__Programlar__{bolumId}=teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans</c>).
    /// Tanımlı değilse program sitedeki lisans programları arasında fakülte ve bölüm adından bulunur.
    /// </summary>
    public Dictionary<string, string> Programlar { get; set; } = [];
}

/// <summary>
/// Bölümün ders verisini Bologna sitesinin herkese açık sayfalarından okur (giriş gerekmez): program dersleri listesinden kod, ad, yarıyıl,
/// AKTS ve tür; her dersin ayrıntısından öğrenme çıktıları ve öğretim elemanları. Sitede e-posta olmadığından hocalar yalnız adıyla gelir
/// (<see cref="KaynakHoca"/>); eşleştirme <see cref="HocaEslestirici"/>'de. Sitede ulusal kredi yoktur (boş gelir, sistemdeki değer korunur)
/// ve öğretim türü (NÖ/İÖ) yoktur. Siteye aynı anda en fazla <see cref="BolognaAyarlari.EsZamanliIstek"/> istek gider.
/// </summary>
public sealed class BolognaWebDersVeriKaynagi(HttpClient http, BolognaAyarlari ayar, ILogger<BolognaWebDersVeriKaynagi> log) : IDersVeriKaynagi
{
    public const string Sayfa = "Bologna";

    public string Kod => DersVeriKaynaklari.BolognaWeb;

    public string Ad => "Bologna sitesi";

    private string Temel => ayar.TemelAdres.TrimEnd('/');

    private string ErisilemediMesaji =>
        $"Bologna sitesine ({Temel}) ulaşılamadı. Bir süre sonra yeniden deneyin ya da ders verisini Excel şablonuyla aktarın " +
        "(\"Boş Şablonu İndir\" ile şablonu indirip doldurun).";

    public async Task<DersVerisi> OkuAsync(DersKaynagiIstegi istek, IProgress<KaynakIlerlemesi>? ilerleme = null, CancellationToken ct = default)
    {
        var program = await ProgramKoduAsync(istek, ct);
        var liste = BolognaSayfalari.Dersler(await GetirAsync($"{Temel}/tr/Dersler/{program}", ct));
        if (liste.Count == 0)
        {
            throw new IsKuraliHatasi($"Bologna sitesinde \"{program}\" programının ders listesi okunamadı (sayfa biçimi değişmiş olabilir). " +
                "Ders verisini Excel şablonuyla aktarabilirsiniz.");
        }

        var uyarilar = new List<string>();
        var secmeli = liste.Count(d => d.Secmeli);
        var dersler = istek.SecmeliDersler ? liste : liste.Where(d => !d.Secmeli).ToList();
        if (!istek.SecmeliDersler && secmeli > 0)
        {
            uyarilar.Add($"Bologna'daki {secmeli} seçmeli ders alınmadı (\"Seçmeli dersleri de al\" seçilmedi).");
        }

        ilerleme?.Report(new KaynakIlerlemesi(0, dersler.Count));
        var kontrol = 0;
        using var sinir = new SemaphoreSlim(Math.Max(1, ayar.EsZamanliIstek));
        var ayrintilar = await Task.WhenAll(dersler.Select(async d =>
        {
            await sinir.WaitAsync(ct);
            try
            {
                return await AyrintiAsync(program, d, ct);
            }
            finally
            {
                sinir.Release();
                ilerleme?.Report(new KaynakIlerlemesi(Interlocked.Increment(ref kontrol), dersler.Count));
            }
        }));

        return Donustur(program, dersler, ayrintilar, uyarilar);
    }

    private async Task<string> ProgramKoduAsync(DersKaynagiIstegi istek, CancellationToken ct)
    {
        if (istek.BolumId is { } id && ayar.Programlar.TryGetValue(id.ToString(), out var tanimli) && !string.IsNullOrWhiteSpace(tanimli))
        {
            return tanimli.Trim();
        }

        var programlar = BolognaSayfalari.Programlar(await GetirAsync($"{Temel}/tr/partialBirimListele/?id=lisans", ct));
        var fakulte = BaslikMetni.Normallestir(istek.FakulteAdi);
        var bolum = BaslikMetni.Normallestir(istek.BolumAdi);
        var adaylar = programlar
            .Where(p => BaslikMetni.Normallestir(p.Bolum) == bolum && (fakulte.Length == 0 || BaslikMetni.Normallestir(p.Fakulte) == fakulte))
            .ToList();
        var secilen = adaylar.Count == 1 ? adaylar[0] : adaylar.FirstOrDefault(p => BaslikMetni.Normallestir(p.Program) == bolum);
        return secilen?.Kod ?? throw new IsKuraliHatasi(
            $"Bologna sitesinde \"{istek.FakulteAdi} / {istek.BolumAdi}\" lisans programı bulunamadı. Program kodu " +
            $"Bologna__Programlar__{istek.BolumId} ayarıyla verilebilir; ya da ders verisini Excel şablonuyla aktarın.");
    }

    /// <returns>Ayrıntı ya da (alınamadıysa) nedeni.</returns>
    private async Task<(BolognaDersAyrintisi? Ayrinti, string? Hata)> AyrintiAsync(string program, BolognaDersSatiri d, CancellationToken ct)
    {
        if (d.AyrintiId is null)
        {
            return (null, "ders listesinde ayrıntı bağlantısı yok");
        }

        try
        {
            var html = await GetirAsync($"{Temel}/Home/IDersAyrinti?id={Uri.EscapeDataString(d.AyrintiId)}&lang=tr&programId={Uri.EscapeDataString(program)}", ct);
            return (BolognaSayfalari.Ayrinti(html), null);
        }
        catch (IsKuraliHatasi)
        {
            return (null, "ayrıntı sayfası alınamadı");
        }
    }

    private DersVerisi Donustur(
        string program, IReadOnlyList<BolognaDersSatiri> liste, IReadOnlyList<(BolognaDersAyrintisi? Ayrinti, string? Hata)> ayrintilar, List<string> uyarilar)
    {
        var dersler = new List<KaynakDers>();
        var ciktilar = new List<KaynakCikti>();
        var hocalar = new List<KaynakHoca>();
        var hatalar = new List<AktarimHatasi>();
        var ciktisiz = new List<string>();
        for (var i = 0; i < liste.Count; i++)
        {
            var d = liste[i];
            var (a, hata) = ayrintilar[i];
            var satir = i + 1;
            string kod;
            try
            {
                kod = DersKodu.Dogrula(d.Kod);
            }
            catch (IsKuraliHatasi e)
            {
                hatalar.Add(new AktarimHatasi(Sayfa, satir, $"{d.Kod} {d.Ad}: {e.Message}"));
                continue;
            }

            if (dersler.Any(x => x.Kod == kod))
            {
                continue; // Aynı ders iki yarıyılda listelenmişse ilki alınır.
            }

            var ad = d.Ad.Length > Ders.AdEnUzun ? d.Ad[..Ders.AdEnUzun] : d.Ad;
            var yariyil = d.Yariyil is >= 1 and <= 12 ? d.Yariyil : a?.Yariyil;
            dersler.Add(new KaynakDers(satir, kod, ad, yariyil, yariyil is { } y && y % 2 == 0 ? Donem.Bahar : Donem.Guz, null, null, d.Akts ?? a?.Akts));

            if (a is null)
            {
                hatalar.Add(new AktarimHatasi(Sayfa, satir, $"{kod} {ad}: {hata}. Öğrenme çıktıları ve öğretim elemanları okunamadı; yeniden okumayı deneyin."));
                continue;
            }

            foreach (var (sira, metin) in a.Ciktilar.DistinctBy(c => c.Sira))
            {
                try
                {
                    ciktilar.Add(new KaynakCikti(satir, kod, sira, CiktiMetni.Denetle(metin)));
                }
                catch (IsKuraliHatasi e)
                {
                    hatalar.Add(new AktarimHatasi(Sayfa, satir, $"{kod} dersinin {sira}. öğrenme çıktısı: {e.Message}"));
                }
            }

            if (a.Ciktilar.Count == 0)
            {
                ciktisiz.Add(kod);
            }

            // Dersi veren: "Öğretim Elemanı" satırları; yoksa (seçmeli derslerde olduğu gibi) koordinatör.
            var verenler = a.Hocalar.Where(h => h.Tip.StartsWith("Öğretim", StringComparison.OrdinalIgnoreCase)).Select(h => h.Ad).ToList();
            if (verenler.Count == 0)
            {
                verenler = a.Hocalar.Where(h => h.Tip.StartsWith("Koordinat", StringComparison.OrdinalIgnoreCase)).Select(h => h.Ad).ToList();
            }

            if (verenler.Count == 0 && d.Koordinator is { } koordinator)
            {
                verenler.Add(koordinator);
            }

            hocalar.AddRange(verenler.DistinctBy(HocaAdi.Anahtar).Select(h => new KaynakHoca(kod, h, AtamaRolu.OgretimElemani)));
        }

        if (ciktisiz.Count > 0)
        {
            uyarilar.Add($"Bologna'da öğrenme çıktısı girilmemiş dersler: {string.Join(", ", ciktisiz)}.");
        }

        log.LogInformation("Bologna {Program}: {Ders} ders, {Cikti} çıktı, {Hoca} hoca ataması, {Hata} hata", program, dersler.Count, ciktilar.Count, hocalar.Count, hatalar.Count);
        return new DersVerisi(dersler, ciktilar, [], [], hatalar, hocalar, uyarilar, Uri.TryCreate(Temel, UriKind.Absolute, out var u) ? u.Host : Temel);
    }

    /// <summary>Sayfayı getirir; başarısızsa bir kez yeniden dener. Yine olmazsa Türkçe <see cref="IsKuraliHatasi"/> (Excel önerisiyle).</summary>
    private async Task<string> GetirAsync(string adres, CancellationToken ct)
    {
        for (var deneme = 1; ; deneme++)
        {
            try
            {
                using var zaman = CancellationTokenSource.CreateLinkedTokenSource(ct);
                zaman.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, ayar.ZamanAsimiSaniye)));
                using var yanit = await http.GetAsync(adres, zaman.Token);
                if (yanit.StatusCode == HttpStatusCode.OK)
                {
                    return await yanit.Content.ReadAsStringAsync(zaman.Token);
                }

                log.LogWarning("Bologna {Adres}: HTTP {Durum} ({Deneme}. deneme)", adres, (int)yanit.StatusCode, deneme);
            }
            catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !ct.IsCancellationRequested))
            {
                log.LogWarning("Bologna {Adres}: {Hata} ({Deneme}. deneme)", adres, e.GetType().Name, deneme);
            }

            if (deneme >= 2)
            {
                throw new IsKuraliHatasi(ErisilemediMesaji);
            }

            await Task.Delay(ayar.YenidenDenemeBekleme, ct);
        }
    }
}
