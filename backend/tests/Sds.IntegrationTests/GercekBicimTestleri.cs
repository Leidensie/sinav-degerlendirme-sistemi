using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Sds.Application.Dersler;
using Sds.Application.Eslestirme;
using Sds.Application.Puanlama;
using Sds.Application.Sinavlar;
using Sds.Domain.Eslestirme;
using Sds.Domain.Sinavlar;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>
/// Hocanın verdiği gerçek dosyaların biçimiyle sihirbazın 1–4. adımları: optik yükle, anahtar satırları ön seçili, eşleştirme
/// önerileri onaylanır, ham puanlar. Biri sahte adlı küçük dosyalarla (CI'de çalışır), biri repoya girmeyen gerçek dosyalarla
/// (<c>gercek-veri/</c> yoksa atlanır).
/// </summary>
public class GercekBicimTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private string _token = string.Empty;
    private string _sinav = string.Empty;

    [Fact]
    public async Task Gercek_bicimli_sahte_dosyalarla_sihirbaz_ham_puana_kadar_ilerler()
    {
        var klasor = Path.Combine(AppContext.BaseDirectory, "TestVerisi");

        var s = await CalistirAsync(
            await File.ReadAllBytesAsync(Path.Combine(klasor, "optik-gercek-bicim.txt")),
            await File.ReadAllBytesAsync(Path.Combine(klasor, "sinif-listesi-gercek-bicim.xlsx")));

        s.OptikOgrenci.Should().Be(6);
        s.Liste.Should().Be(7);
        s.Otomatik.Should().Be(4);
        s.Oneriler.Should().BeEquivalentTo([
            (OneriTuru.BenzerNumara, "223301005", "203301005"),
            (OneriTuru.OkunamayanHane, "2333010 7", "233301047"),
        ]);
        s.Girmeyenler.Should().Equal("233301010");
        s.HamPuanlar.Should().BeEquivalentTo(new Dictionary<string, decimal>
        {
            ["233301001"] = 100,
            ["233301002"] = 80,
            ["203301005"] = 40,
            ["233301047"] = 36,
            ["233301008"] = 0,
            ["233301009"] = 60,
        });
        s.Ortalama.Should().BeApproximately(52.67m, 0.005m);
    }

    /// <summary>
    /// Gerçek dosyalarla beklenen sonuç (dosyalar elle incelenerek çıkarıldı). Kişisel veri repoya girmesin diye öğrenciler adla değil,
    /// optik dosyasındaki satır numarasıyla anılır (satır → numara eşlemesi testte dosyadan okunur).
    /// </summary>
    [GercekVeriFact]
    public async Task Gercek_dosyalarla_eslestirme_ve_ham_puanlar_beklenen_sonucu_verir()
    {
        var s = await CalistirAsync(
            await File.ReadAllBytesAsync(GercekVeri.Yol(GercekVeri.Optik)),
            await File.ReadAllBytesAsync(GercekVeri.Yol(GercekVeri.SinifListesi)));

        s.OptikOgrenci.Should().Be(15);
        s.Liste.Should().Be(17);
        s.Otomatik.Should().Be(13);
        s.Oneriler.Select(o => (o.Tur, s.OptikSatiri[o.OptikNo])).Should().BeEquivalentTo([
            (OneriTuru.BenzerNumara, 14),      // tek hanesi farklı numara
            (OneriTuru.OkunamayanHane, 11),    // numarasında okunamayan hane var
        ]);
        s.Oneriler.Single(o => o.Tur == OneriTuru.OkunamayanHane).OptikNo.Should().Contain(" ");
        s.Girmeyenler.Should().HaveCount(2);

        // Soru başı 4 puan; satır numarasıyla.
        var satirPuani = s.HamPuanSatirla;
        satirPuani[5].Should().Be(84);
        satirPuani[17].Should().Be(80);
        satirPuani[11].Should().Be(36);
        satirPuani[13].Should().Be(0);
        s.HamPuanlar.Should().HaveCount(15);
        s.Ortalama.Should().BeApproximately(30.13m, 0.005m);
    }

    private sealed record Sonuc(
        int OptikOgrenci,
        int Liste,
        int Otomatik,
        IReadOnlyList<(OneriTuru Tur, string OptikNo, string ListeNo)> Oneriler,
        IReadOnlyList<string> Girmeyenler,
        IReadOnlyDictionary<string, decimal> HamPuanlar,
        IReadOnlyDictionary<int, decimal> HamPuanSatirla,
        IReadOnlyDictionary<string, int> OptikSatiri,
        decimal Ortalama);

    /// <summary>Adım 1–3'ü arayüzün yaptığı çağrılarla yürütür: anahtar sunucunun önerdiği başlangıç değeriyle kaydedilir, tüm öneriler onaylanır.</summary>
    private async Task<Sonuc> CalistirAsync(byte[] optik, byte[] liste)
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        var ders = await OkuAsync<DersOzetiDto>(await Istemci(_token).PostAsJsonAsync(
            "/api/dersler", new { kod = "BIL301", ad = "Veri Yapıları", yil = "2026-2027", donem = "Guz" }));
        (await Istemci(_token).PostAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        _sinav = $"/api/dersler/{ders.Id}/sinavlar/Vize";

        // Adım 1
        var dosyalar = await YukleAsync("optik", "optik.txt", optik);
        dosyalar.Optik!.Hatalar.Should().BeEmpty();
        dosyalar.Optik.Kodlama.Should().Be("UTF-8");
        dosyalar.Optik.SoruSayisi.Should().Be(25, "satır sonundaki boşluklar soru sayılmaz");
        dosyalar.Optik.AnahtarSatiriSayisi.Should().Be(2);
        dosyalar.Optik.Uyarilar.Should().ContainSingle(u => u.Mesaj.Contains("okunamayan hane"));
        dosyalar = await YukleAsync("sinif-listesi", "liste.xlsx", liste);
        dosyalar.SinifListeleri.Single().Hatalar.Should().BeEmpty();
        dosyalar.Tamam.Should().BeTrue();

        // Adım 2: A ve B anahtar satırları (000000000) ön seçili; hoca dokunmadan "İleri".
        var anahtar = await OkuAsync<CevapAnahtariDto>(await Istemci(_token).GetAsync($"{_sinav}/cevap-anahtari"));
        anahtar.Kaydedildi.Should().BeFalse();
        anahtar.SoruSayisi.Should().Be(25);
        anahtar.KitapcikSayisi.Should().Be(2);
        anahtar.Kitapciklar.Select(k => (k.Kitapcik, k.KaynakSatirNo)).Should().Equal(("A", 1), ("B", 2));
        anahtar.Kitapciklar.Should().OnlyContain(k => k.Cevaplar.All(c => c.Length == 1));
        await OkuAsync<CevapAnahtariDto>(await Istemci(_token).PutAsJsonAsync($"{_sinav}/cevap-anahtari", new
        {
            anahtar.MaksPuan,
            anahtar.SoruSayisi,
            anahtar.KitapcikSayisi,
            anahtar.DinamikPuan,
            anahtar.CokluDogru,
            anahtar.Kitapciklar,
        }));
        (await PostAsync<CevapAnahtariDto>("cevap-anahtari/tamamla")).Tamamlandi.Should().BeTrue();

        // Adım 3
        var e = await OkuAsync<EslestirmeDto>(await Istemci(_token).GetAsync($"{_sinav}/eslestirme"));
        var optikNo = e.Optik.ToDictionary(o => o.Id, o => o.OgrenciNo);
        var listeNo = e.Liste.ToDictionary(l => l.Id, l => l.OgrenciNo);
        var optikSatiri = e.Optik.ToDictionary(o => o.OgrenciNo, o => o.SatirNo);
        var oneriler = e.Oneriler.Select(o => (o.Tur, optikNo[o.OptikId], listeNo[o.ListeId])).ToList();
        var (optikToplam, listeToplam, otomatik) = (e.Sayilar.OptikToplam, e.Sayilar.ListeToplam, e.Sayilar.Eslesen);
        e.Sayilar.Oneri.Should().Be(e.Sayilar.OptikEslesmemis, "eşleşmeyen her optik kaydı için bir öneri var");

        e = await PostAsync<EslestirmeDto>("eslestirme/eslestir", new
        {
            kaynak = "Oneri",
            ciftler = e.Oneriler.Select(o => new { optikId = o.OptikId, listeId = o.ListeId }).ToArray(),
        });
        e.Sayilar.OptikEslesmemis.Should().Be(0);
        e.TamamlanmaHatalari.Should().BeEmpty();
        (await PostAsync<EslestirmeDto>("eslestirme/tamamla")).Tamamlandi.Should().BeTrue();
        var listeyeOptikSatiri = e.Optik.Where(o => o.EslesenListeId is not null)
            .ToDictionary(o => listeNo[o.EslesenListeId!.Value], o => o.SatirNo);

        // Adım 4: ham puanlar
        var t = await OkuAsync<NotDuzenlemeDto>(await Istemci(_token).GetAsync($"{_sinav}/not-duzenleme"));
        var girenler = t.Ogrenciler.Where(o => o.Durum == OgrenciDurumu.Girdi).ToList();
        return new Sonuc(
            optikToplam,
            listeToplam,
            otomatik,
            oneriler,
            t.Ogrenciler.Where(o => o.Durum == OgrenciDurumu.Girmedi).Select(o => o.OgrenciNo).ToList(),
            girenler.ToDictionary(o => o.OgrenciNo, o => o.HamPuan),
            girenler.ToDictionary(o => listeyeOptikSatiri[o.OgrenciNo], o => o.HamPuan),
            optikSatiri,
            t.Ozet.Ortalama ?? 0);
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        if (!yanit.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        }

        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private async Task<DosyalarDto> YukleAsync(string tur, string dosyaAdi, byte[] icerik)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", dosyaAdi);
        return await OkuAsync<DosyalarDto>(await Istemci(_token).PostAsync($"{_sinav}/dosyalar/{tur}", form));
    }

    private async Task<T> PostAsync<T>(string yol, object? govde = null) =>
        await OkuAsync<T>(await Istemci(_token).PostAsJsonAsync($"{_sinav}/{yol}", govde ?? new { }));
}

/// <summary>Repoya girmeyen gerçek dosyalar (kök dizindeki <c>gercek-veri/</c>); bulunamazsa testler atlanır.</summary>
public static class GercekVeri
{
    public const string Optik = "ornek_optik_cikti.txt";
    public const string SinifListesi = "Sinif_Listesi.xlsx";

    public static string? Klasor { get; } = Bul();

    public static string Yol(string dosya) => Path.Combine(Klasor ?? throw new InvalidOperationException("gercek-veri/ yok"), dosya);

    private static string? Bul()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var aday = Path.Combine(d.FullName, "gercek-veri");
            if (File.Exists(Path.Combine(aday, Optik)) && File.Exists(Path.Combine(aday, SinifListesi)))
            {
                return aday;
            }
        }

        return null;
    }
}

/// <summary>Gerçek dosyalar yoksa (CI, başka makine) testi atlar.</summary>
public sealed class GercekVeriFactAttribute : FactAttribute
{
    public GercekVeriFactAttribute()
    {
        if (GercekVeri.Klasor is null)
        {
            Skip = "gercek-veri/ klasöründe gerçek optik ve sınıf listesi dosyaları yok (repoya girmez).";
        }
    }
}
