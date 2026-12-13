using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Analiz;
using Sds.Application.IslemKayitlari;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.YapayZeka;
using Sds.Domain.IslemKayitlari;
using Sds.Domain.Sinavlar;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>
/// Yapay zeka destekli işler (GEREKSINIMLER-v2 §8), gerçek API yerine <see cref="SahteYapayZeka"/> ile: öneriler yalnız önizlemedir,
/// her çağrı model adıyla işlem kaydına yazılır, öğrenci adı/numarası servise gitmez, servis yokken manuel yollar çalışır.
/// </summary>
public partial class OgrenmeCiktilariTestleri
{
    private static Dictionary<string, string> Siklar(params string[] metinler) =>
        metinler.Select((m, i) => (Harf: ((char)('A' + i)).ToString(), m)).ToDictionary(x => x.Harf, x => x.m);

    private static SoruMetni[] Metinler(int n, string onEk) =>
        Enumerable.Range(1, n).Select(i => new SoruMetni(i, $"{onEk} soru {i}", Siklar("bir", "iki", "üç", "dört", "beş"), null, null, false)).ToArray();

    private async Task<HttpResponseMessage> KitapcikYukleAsync(string s, string kitapcik, string dosyaAdi = "vize-a.pdf")
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent("%PDF-1.4 sahte"u8.ToArray());
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(dosya, "dosya", dosyaAdi);
        form.Add(new StringContent(kitapcik), "kitapcik");
        return await Istemci(_token).PostAsync($"{s}/yapay-zeka/kitapcik", form);
    }

    private async Task<List<IslemKaydiDto>> YapayZekaKayitlariAsync() =>
        (await GetAsync<IslemKayitlariDto>($"/api/islem-kayitlari?kapsam=Kendi&tur={IslemTuru.YapayZeka}")).Kayitlar.ToList();

    [Fact]
    public async Task Yapay_zeka_yokken_acik_mesaj_doner_cagri_kaydedilir_manuel_yollar_calisir()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel veri yapılarını açıklar", [1, 2]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari/tamamla");

        var yanit = await Istemci(_token).PostAsync($"{s}/yapay-zeka/degerlendirme", null);

        yanit.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("elle tamamlayabilirsiniz");
        var kayit = (await YapayZekaKayitlariAsync()).Single();
        kayit.Aciklama.Should().Contain("Model: yapılandırılmadı").And.Contain("Başarısız");

        // Manuel yol: değerlendirme elle yazılır.
        (await PutAsync<DegerlendirmeDto>($"{s}/degerlendirme", new { metin = "  Elle yazılan değerlendirme.  " })).Metin.Should().Be("Elle yazılan değerlendirme.");
        (await GetAsync<SinavAnaliziDto>($"{s}/analiz")).Genel.Degerlendirme.Should().Be("Elle yazılan değerlendirme.");
    }

    [Fact]
    public async Task Kitapcik_okunur_onaylanir_esleme_ve_cikti_onerisi_temizlenmis_onizleme_doner()
    {
        Fabrika.YapayZeka.Etkin = true;
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");
        var n = Veri.SoruSayisi;

        Fabrika.YapayZeka.Ayristirma = new KitapcikAyristirmasi(Metinler(n, "A"), ["3. sorudaki şekil okunamadı."]);
        var onizleme = await OkuAsync<KitapcikOnizlemesiDto>(await KitapcikYukleAsync(s, "a"));
        onizleme.Kitapcik.Should().Be("A");
        onizleme.Sorular.Should().HaveCount(n);
        onizleme.Model.Should().Be(SahteYapayZeka.Model);
        (await GetAsync<KitapcikMetinleriDto>($"{s}/kitapcik-metinleri")).Kitapciklar.Should().BeEmpty("önizleme kendiliğinden kaydedilmez");

        (await KitapcikYukleAsync(s, "A", "kitapcik.exe")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Eşleme önerisi iki kitapçığın onaylı metnini ister.
        (await Istemci(_token).PostAsync($"{s}/yapay-zeka/kitapcik-esleme?kitapcik=B", null)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await PutAsync<KitapcikMetinleriDto>($"{s}/kitapcik-metinleri", new { kitapcik = "A", sorular = onizleme.Sorular });
        var bSorulari = Metinler(n, "B");
        var kayitli = await PutAsync<KitapcikMetinleriDto>($"{s}/kitapcik-metinleri", new { kitapcik = "B", sorular = bSorulari });
        kayitli.Kitapciklar.Select(k => k.Kitapcik).Should().Equal("A", "B");

        Fabrika.YapayZeka.Eslemeler =
        [
            new(1, Veri.BdenAya[0] + 1, "badc", "aynı soru"),
            new(2, 999, "ABCD", null),
            new(3, 1, "AAB", null),
        ];
        var esleme = await PostAsync<List<SoruEslemeOnerisi>>($"{s}/yapay-zeka/kitapcik-esleme?kitapcik=B");
        esleme[0].Should().Be(new SoruEslemeOnerisi(1, Veri.BdenAya[0] + 1, "BADC", "aynı soru"));
        esleme[1].ASoruNo.Should().BeNull("aralık dışı numara önerilmez");
        esleme[2].SikEslemesi.Should().BeNull("geçersiz şık eşlemesi önerilmez");

        // Öğretim elemanı öneriyi onaylayıp şık eşlemesiyle kaydeder.
        var sik = Enumerable.Repeat<string?>(null, n).ToArray();
        sik[0] = "BADC";
        var kitapcik = await PutAsync<OgrenmeCiktilariDto>($"{s}/kitapcik-eslemesi", new
        {
            eslemeler = new Dictionary<string, int[]> { ["B"] = Veri.BdenAya.Select(a => a + 1).ToArray() },
            sikEslemeleri = new Dictionary<string, string?[]> { ["B"] = sik },
        });
        kitapcik.Kitapciklar.Single(k => k.Kitapcik == "B").SikEslemeleri![0].Should().Be("BADC");

        Fabrika.YapayZeka.CiktiOnerileri = [new(1, 1, null, "tanım"), new(2, 2, 2, null), new(3, 7, null, null)];
        var cikti = await PostAsync<List<SoruCiktiOnerisi>>($"{s}/yapay-zeka/cikti-onerisi", new
        {
            ciktilar = new[] { new CiktiMetni(1, "Temel veri yapılarını açıklar"), new CiktiMetni(2, "Karmaşıklık analizi yapar") },
        });
        cikti.Should().Equal(new SoruCiktiOnerisi(1, 1, null, "tanım"), new SoruCiktiOnerisi(2, 2, null, null), new SoruCiktiOnerisi(3, null, null, null));
        var (sorular, _) = ((IReadOnlyList<SoruMetni>, IReadOnlyList<CiktiMetni>))Fabrika.YapayZeka.Istekler[^1];
        sorular.Should().HaveCount(n);
        sorular[0].Metin.Should().Be("A soru 1", "öneri onaylı A kitapçığı metinleriyle yapılır");

        var kayitlar = await YapayZekaKayitlariAsync();
        kayitlar.Should().HaveCount(3, "servise gitmeden reddedilen (400) istekler yapay zeka çağrısı sayılmaz");
        kayitlar.Should().OnlyContain(k => k.Aciklama.Contains($"Model: {SahteYapayZeka.Model}"));
    }

    [Fact]
    public async Task Metinleri_ayni_kitapciklar_yapay_zeka_olmadan_kesin_eslenir()
    {
        await GirisVeDersAsync(); // yapay zeka yapılandırılmamış: servis çağrılsaydı 503 dönerdi
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");
        var n = Veri.SoruSayisi;
        SoruMetni Soru(int no, int aNo, params string[] siklar) => new(no, $"Ortak soru {aNo}", Siklar(siklar), null, null, false);

        var a = Enumerable.Range(1, n).Select(i => Soru(i, i, $"{i}-a", $"{i}-b", $"{i}-c", $"{i}-d")).ToArray();
        // B: sorular ters sırada; ilk sorunun şıkları da karışık.
        var b = Enumerable.Range(1, n).Select(i => n + 1 - i)
            .Select((aNo, i) => i == 0 ? Soru(1, aNo, $"{aNo}-c", $"{aNo}-a", $"{aNo}-d", $"{aNo}-b") : Soru(i + 1, aNo, $"{aNo}-a", $"{aNo}-b", $"{aNo}-c", $"{aNo}-d"))
            .ToArray();
        await PutAsync<KitapcikMetinleriDto>($"{s}/kitapcik-metinleri", new { kitapcik = "A", sorular = a });
        await PutAsync<KitapcikMetinleriDto>($"{s}/kitapcik-metinleri", new { kitapcik = "B", sorular = b });

        var esleme = await PostAsync<List<SoruEslemeOnerisi>>($"{s}/yapay-zeka/kitapcik-esleme?kitapcik=B");

        esleme.Should().HaveCount(n);
        esleme[0].Should().Be(new SoruEslemeOnerisi(1, n, "CADB", MetinEslestirici.KesinGerekce));
        esleme.Select(e => e.ASoruNo).Should().Equal(Enumerable.Range(1, n).Select(i => (int?)(n + 1 - i)));
        esleme.Skip(1).Should().OnlyContain(e => e.SikEslemesi == null);
        Fabrika.YapayZeka.Istekler.Should().BeEmpty();
    }

    [Fact]
    public async Task Degerlendirme_taslagi_ogrenci_bilgisi_gondermez_kaydedilince_forma_yazilir()
    {
        Fabrika.YapayZeka.Etkin = true;
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel veri yapılarını açıklar", [1, 2, 3]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari/tamamla");

        Fabrika.YapayZeka.Degerlendirme = "Genel başarı orta düzeydedir.\r\n\r\n\r\n- 3. soru tekrar anlatılmalı.";
        var taslak = await PostAsync<DegerlendirmeDto>($"{s}/yapay-zeka/degerlendirme");

        taslak.Metin.Should().Be("Genel başarı orta düzeydedir.\n\n- 3. soru tekrar anlatılmalı.");
        (await GetAsync<SinavAnaliziDto>($"{s}/analiz")).Genel.Degerlendirme.Should().BeNull("taslak kaydedilmez");
        var veri = Fabrika.YapayZeka.Istekler.OfType<DegerlendirmeVerisi>().Single();
        veri.Giren.Should().Be(108);
        veri.Sorular.Should().HaveCount(Veri.SoruSayisi);
        veri.Ciktilar.Single().Kod.Should().Be("ÖÇ1");
        var json = JsonSerializer.Serialize(veri, new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        foreach (var o in Veri.Ogrenciler)
        {
            json.Should().NotContain(o.No).And.NotContain(o.AdSoyad);
        }

        await PutAsync<DegerlendirmeDto>($"{s}/degerlendirme", new { metin = taslak.Metin + " Düzenlendi." });
        var form = await Istemci(_token).GetAsync($"{s}/analiz/resmi-form");
        using var kitap = new XLWorkbook(await form.Content.ReadAsStreamAsync());
        kitap.Worksheets.SelectMany(w => w.CellsUsed()).Should().Contain(c => c.GetString().EndsWith("Düzenlendi."));
    }
}
