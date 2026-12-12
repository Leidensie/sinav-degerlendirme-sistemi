using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Application.Dersler;
using Sds.Application.Eslestirme;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Puanlama;
using Sds.Application.Sinavlar;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;
using Sds.OrnekVeri;

namespace Sds.IntegrationTests;

/// <summary>
/// Sihirbazın 5. adımı ve Sınav Başarı Analiz Raporu, örnek veri üreticisinin dosyalarıyla (GEREKSINIMLER §7.5, §7.6, §9.1).
/// Beklenen değerler sistemden bağımsız olarak örnek veriden (B→A eşlemesi <see cref="OrnekVeriSeti.BdenAya"/>) hesaplanır.
/// </summary>
public partial class OgrenmeCiktilariTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly OrnekVeriSeti Veri = OrnekVeriUretici.Uret();
    private static readonly IReadOnlyDictionary<string, byte[]> Dosyalar = OrnekVeriYazici.Dosyalar(Veri);

    private string _token = string.Empty;
    private Guid _dersId;

    private string Sinav(string tur) => $"/api/dersler/{_dersId}/sinavlar/{tur}";

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        if (!yanit.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        }

        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private async Task<T> PostAsync<T>(string yol, object? govde = null) =>
        await OkuAsync<T>(await Istemci(_token).PostAsJsonAsync(yol, govde ?? new { }, JsonAyarlari.Api));

    private async Task<T> PutAsync<T>(string yol, object govde) =>
        await OkuAsync<T>(await Istemci(_token).PutAsJsonAsync(yol, govde, JsonAyarlari.Api));

    private async Task<T> GetAsync<T>(string yol) => await OkuAsync<T>(await Istemci(_token).GetAsync(yol));

    private async Task GirisVeDersAsync()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        _dersId = await DersAcAsync(await KullaniciIdAsync("hoca@selcuk.edu.tr"));
    }

    private async Task DosyaYukleAsync(string sinav, string tur, string dosyaAdi)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(Dosyalar[dosyaAdi]);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", dosyaAdi);
        await OkuAsync<DosyalarDto>(await Istemci(_token).PostAsync($"{sinav}/dosyalar/{tur}", form));
    }

    /// <summary>Örnek dosyalarla 1–4. adımlar (A/B kitapçık, dinamik puan: her soru 4 puan).</summary>
    private async Task DortAdimAsync(string tur)
    {
        await PostAsync<SinavDto>($"/api/dersler/{_dersId}/sinavlar", new { tur, format = "CoktanSecmeli" });
        var s = Sinav(tur);
        await DosyaYukleAsync(s, "optik", "optik.txt");
        await DosyaYukleAsync(s, "sinif-listesi", "sinif-listesi-sube-1.xlsx");
        await DosyaYukleAsync(s, "sinif-listesi", "sinif-listesi-sube-2.xlsx");
        await PutAsync<CevapAnahtariDto>($"{s}/cevap-anahtari", new
        {
            maksPuan = 100,
            soruSayisi = Veri.SoruSayisi,
            kitapcikSayisi = 2,
            dinamikPuan = true,
            cokluDogru = false,
            kitapciklar = new[]
            {
                new { kitapcik = "A", kaynakSatirNo = (int?)Veri.AnahtarSatirNo(), cevaplar = Veri.AnahtarA.Select(c => c.ToString()).ToArray(), puanlar = Array.Empty<decimal>() },
                new { kitapcik = "B", kaynakSatirNo = (int?)null, cevaplar = Veri.AnahtarB.Select(c => c.ToString()).ToArray(), puanlar = Array.Empty<decimal>() },
            },
        });
        await PostAsync<CevapAnahtariDto>($"{s}/cevap-anahtari/tamamla");
        var e = await GetAsync<EslestirmeDto>($"{s}/eslestirme");
        if (e.Oneriler.Count > 0)
        {
            await PostAsync<EslestirmeDto>($"{s}/eslestirme/eslestir", new
            {
                kaynak = "Oneri",
                ciftler = e.Oneriler.Select(o => new { optikId = o.OptikId, listeId = o.ListeId }).ToArray(),
            });
        }

        await PostAsync<EslestirmeDto>($"{s}/eslestirme/tamamla");
        await PostAsync<NotDuzenlemeDto>($"{s}/not-duzenleme/tamamla");
    }

    private Task<OgrenmeCiktilariDto> EsleAsync(string tur) =>
        PutAsync<OgrenmeCiktilariDto>($"{Sinav(tur)}/kitapcik-eslemesi", new { eslemeler = new Dictionary<string, int[]> { ["B"] = Veri.BdenAya.Select(a => a + 1).ToArray() } });

    private static object Cikti(Guid? id, string aciklama, IEnumerable<int> sorular) => new { ogrenmeCiktisiId = id, aciklama, sorular = sorular.ToArray() };

    /// <summary>Öğrencinin A numarasına göre doğru cevapladığı sorular, örnek veriden bağımsız olarak.</summary>
    private static HashSet<int> DogruSorular(OrnekOgrenci o)
    {
        var satir = Veri.OptikSatirlari.Single(s => s.Ogrenci == o);
        var dogru = new HashSet<int>();
        for (var j = 0; j < Veri.SoruSayisi; j++)
        {
            var cevap = char.ToUpperInvariant(satir.Cevaplar[j]);
            if (satir.Kitapcik == 'B' ? cevap == Veri.AnahtarB[j] : cevap == Veri.AnahtarA[j])
            {
                dogru.Add(satir.Kitapcik == 'B' ? Veri.BdenAya[j] + 1 : j + 1);
            }
        }

        return dogru;
    }

    [Fact]
    public async Task Ornek_veriyle_cikti_basarisi_bagimsiz_hesapla_birebir_ayni()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");

        var adim = await GetAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari");
        adim.Hazir.Should().BeTrue();
        adim.KitapcikEslemesiGerekli.Should().BeTrue();
        adim.TamamlanmaHatalari.Should().Contain("Kitapçık soru eşleştirmesini kaydedin.");

        (await EsleAsync("Vize")).KitapcikEslemesiTamam.Should().BeTrue();
        var oc1 = Enumerable.Range(1, 10).ToArray();
        var oc2 = Enumerable.Range(8, 18).ToArray();
        var kayit = await PutAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { Cikti(null, "Temel veri yapılarını açıklar", oc1), Cikti(null, "Algoritma karmaşıklığını analiz eder", oc2) },
        });
        kayit.Ciktilar.Select(c => (c.Kod, c.ToplamPuan)).Should().Equal(("ÖÇ1", 40m), ("ÖÇ2", 72m));
        kayit.Uyarilar.Should().BeEmpty();
        kayit.TamamlanmaHatalari.Should().BeEmpty();

        var tamam = await PostAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari/tamamla");
        tamam.Sinav.Durum.Should().Be(SinavDurumu.Tamamlandi);
        tamam.Sinav.TamamlananAdim.Should().Be(5);

        var a = await GetAsync<SinavAnaliziDto>($"{s}/analiz");
        a.Kurallar.Should().Be(AnalizKurallari.Varsayilan);
        a.Ozet.Giren.Should().Be(108);
        a.SoruAnaliziOgrenciSayisi.Should().Be(108);

        var girenler = Veri.Ogrenciler.Except(Veri.Girmeyenler).ToList();
        var dogrular = girenler.ToDictionary(o => o.No, DogruSorular);
        decimal Basari(string no, int[] sorular) => (decimal)sorular.Count(dogrular[no].Contains) / sorular.Length * 100;

        foreach (var o in girenler)
        {
            var satir = a.Ogrenciler.Single(x => x.OgrenciNo == o.No);
            satir.CiktiBasarilari[a.Ciktilar[0].Id]!.Value.Should().BeApproximately(Basari(o.No, oc1), 0.0001m, o.No);
            satir.CiktiBasarilari[a.Ciktilar[1].Id]!.Value.Should().BeApproximately(Basari(o.No, oc2), 0.0001m, o.No);
            satir.Cevaplar!.Where(c => c.Dogru).Select(c => c.SoruNo).Should().BeEquivalentTo(dogrular[o.No], o.No);
        }

        foreach (var (cikti, sorular) in new[] { (a.Ciktilar[0], oc1), (a.Ciktilar[1], oc2) })
        {
            var basarilar = girenler.Select(o => Basari(o.No, sorular)).ToList();
            cikti.Ortalama!.Value.Should().BeApproximately(basarilar.Average(), 0.0001m);
            cikti.UlasanSayisi.Should().Be(basarilar.Count(b => b >= 50));
            cikti.UlasanOrani!.Value.Should().BeApproximately((decimal)basarilar.Count(b => b >= 50) / basarilar.Count * 100, 0.0001m);
        }

        for (var soru = 1; soru <= Veri.SoruSayisi; soru++)
        {
            a.Sorular[soru - 1].DogruSayisi.Should().Be(dogrular.Values.Count(d => d.Contains(soru)), $"A{soru}");
        }

        var puanlar = girenler.Select(o => (decimal)dogrular[o.No].Count * 4).ToList();
        a.BasariliSayisi.Should().Be(puanlar.Count(p => p >= 60));
        a.PuanDagilimi.Sum().Should().Be(108);
        a.Sorular[0].Ciktilar.Should().Equal("ÖÇ1");
        a.Sorular[8].Ciktilar.Should().Equal("ÖÇ1", "ÖÇ2");
    }

    [Fact]
    public async Task Cikti_kimligi_metinden_bagimsiz_finalde_metin_duzeltilse_de_vize_ve_final_ayni_cikti()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        await EsleAsync("Vize");
        var vize = await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { Cikti(null, "Problem cozer", [1, 2, 3]), Cikti(null, "Kod yazar", [4, 5]) },
        });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari/tamamla");
        var problemId = vize.Ciktilar[0].OgrenmeCiktisiId;

        await DortAdimAsync("Final");
        await EsleAsync("Final");

        // "Getir": katalogdan gelen çıktı aynı kimliği kullanır; metni finalde düzeltilir.
        var katalog = await GetAsync<List<KaynakCiktisi>>($"/api/dersler/{_dersId}/ogrenme-ciktilari");
        katalog.Select(k => k.Aciklama).Should().Equal("Problem cozer", "Kod yazar");
        katalog[0].Id.Should().Be(problemId);
        katalog[0].Kullanimlar.Should().Equal("2026-2027 Güz · Vize");

        // Kopyalama kaynağı olarak vize görünür (soru sayısı aynı).
        var kaynaklar = await GetAsync<List<KopyaKaynagiDto>>($"{Sinav("Final")}/ogrenme-ciktilari/kopya-kaynaklari");
        kaynaklar.Should().ContainSingle().Which.Uygun.Should().BeTrue();
        kaynaklar[0].Ciktilar.Select(c => (c.OgrenmeCiktisiId, c.Sorular.Count)).Should().Equal((problemId, 3), (vize.Ciktilar[1].OgrenmeCiktisiId, 2));

        var final = await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Final")}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { Cikti(problemId, "Problem çözer", [10, 11]), Cikti(null, "Yeni çıktı", [12]) },
        });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Final")}/ogrenme-ciktilari/tamamla");

        final.Ciktilar[0].OgrenmeCiktisiId.Should().Be(problemId);
        final.Ciktilar[1].OgrenmeCiktisiId.Should().NotBe(problemId);

        // Vize raporu kendi snapshot'ını gösterir; final yeni metni.
        var vizeAnaliz = await GetAsync<SinavAnaliziDto>($"{Sinav("Vize")}/analiz");
        var finalAnaliz = await GetAsync<SinavAnaliziDto>($"{Sinav("Final")}/analiz");
        vizeAnaliz.Ciktilar[0].Aciklama.Should().Be("Problem cozer");
        finalAnaliz.Ciktilar[0].Aciklama.Should().Be("Problem çözer");
        vizeAnaliz.Ciktilar[0].OgrenmeCiktisiId.Should().Be(finalAnaliz.Ciktilar[0].OgrenmeCiktisiId);

        // Katalogda tek kayıt, en son metinle; dönem düzeyinde kimliğe göre birleştirmede vize ve final aynı çıktı.
        katalog = await GetAsync<List<KaynakCiktisi>>($"/api/dersler/{_dersId}/ogrenme-ciktilari");
        katalog.Should().HaveCount(3);
        katalog.Single(k => k.Id == problemId).Aciklama.Should().Be("Problem çözer");
        katalog.Single(k => k.Id == problemId).Kullanimlar.Should().BeEquivalentTo("2026-2027 Güz · Vize", "2026-2027 Güz · Final");

        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        var gruplar = await db.Set<SinavCiktisi>().GroupBy(c => c.OgrenmeCiktisiId).Select(g => new { g.Key, Sayi = g.Count() }).ToListAsync();
        gruplar.Single(g => g.Key == problemId).Sayi.Should().Be(2);
    }

    [Fact]
    public async Task Ayni_metinle_yeni_eklenen_cikti_yeni_kimlik_alir_baska_dersin_kimligi_kullanilamaz()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        await EsleAsync("Vize");
        var ilk = await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Problem çözer", [1]) } });
        var mevcutId = ilk.Ciktilar[0].OgrenmeCiktisiId;

        // Hoca öneriyi reddedip "yeni çıktı" olarak eklerse yeni kimlik alır (öneri arayüzde yapılır, otomatik birleştirilmez).
        var ikinci = await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { Cikti(mevcutId, "Problem çözer", [1]), Cikti(null, "Problem çözer", [2]) },
        });
        ikinci.Ciktilar.Select(c => c.OgrenmeCiktisiId).Distinct().Should().HaveCount(2);

        // Başka bir ders kodunun çıktısı bu derste kullanılamaz.
        var baskaKodunCiktisi = new OgrenmeCiktisi("BIL302", "Problem çözer", await HocaIdAsync(), DateTimeOffset.UtcNow);
        await using (var scope = Fabrika.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
            db.OgrenmeCiktilari.Add(baskaKodunCiktisi);
            await db.SaveChangesAsync();
        }

        var baskaDers = await Istemci(_token).PutAsJsonAsync(
            $"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(baskaKodunCiktisi.Id, "Problem çözer", [1]) } }, JsonAyarlari.Api);
        baskaDers.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await baskaDers.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("bulunamadı");
    }

    private async Task<Guid> HocaIdAsync()
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<SdsDbContext>();
        return (await db.Kullanicilar.SingleAsync(k => k.Eposta == "hoca@selcuk.edu.tr")).Id;
    }

    [Fact]
    public async Task Tamamlanmamis_sinavda_analiz_acilmaz_tamamlanan_kilitli_duzenlemeye_acilir()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var s = Sinav("Vize");

        var erken = await Istemci(_token).PutAsJsonAsync($"{s}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "A", [1]) } }, JsonAyarlari.Api);
        erken.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await erken.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("kitapçık soru eşleştirmesini");

        await EsleAsync("Vize");
        var bos = await Istemci(_token).PostAsync($"{s}/ogrenme-ciktilari/tamamla", null);
        (await bos.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("en az bir öğrenme çıktısı");

        (await Istemci(_token).GetAsync($"{s}/analiz")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await PutAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "A", [1]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari/tamamla");
        (await Istemci(_token).GetAsync($"{s}/analiz")).StatusCode.Should().Be(HttpStatusCode.OK);

        var kilitli = await Istemci(_token).PostAsync($"{s}/not-duzenleme/tamamla", null);
        kilitli.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var acik = await PostAsync<SinavDto>($"{s}/duzenlemeye-ac");
        acik.Durum.Should().Be(SinavDurumu.Taslak);
        acik.TamamlananAdim.Should().Be(4);
        (await Istemci(_token).GetAsync($"{s}/analiz")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetAsync<OgrenmeCiktilariDto>($"{s}/ogrenme-ciktilari")).Ciktilar.Should().ContainSingle();
    }

    [Fact]
    public async Task Analiz_excel_uc_sayfa_ve_cikti_degerleri()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel kavramlar", [1, 2, 3]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari/tamamla");
        var a = await GetAsync<SinavAnaliziDto>($"{Sinav("Vize")}/analiz");

        var yanit = await Istemci(_token).GetAsync($"{Sinav("Vize")}/analiz/excel");
        yanit.StatusCode.Should().Be(HttpStatusCode.OK);
        yanit.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("BIL301_VIZE_Analiz.xlsx");
        using var kitap = new XLWorkbook(new MemoryStream(await yanit.Content.ReadAsByteArrayAsync()));
        kitap.Worksheets.Select(w => w.Name).Should().Equal("Özet", "Sorular", "Öğrenme Çıktıları");
        var c = kitap.Worksheet("Öğrenme Çıktıları");
        c.Cell(2, 1).GetString().Should().Be("ÖÇ1");
        c.Cell(2, 5).GetValue<decimal>().Should().Be(Math.Round(a.Ciktilar[0].Ortalama!.Value, 2, MidpointRounding.AwayFromZero));
        kitap.Worksheet("Sorular").Cell(2, 4).GetValue<int>().Should().Be(a.Sorular[0].DogruSayisi);
    }

    [Fact]
    public async Task Resmi_form_uc_sayfa_ve_analizle_tutarli_degerler()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel kavramlar", [1, 2, 3]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari/tamamla");
        var a = await GetAsync<SinavAnaliziDto>($"{Sinav("Vize")}/analiz");

        var yanit = await Istemci(_token).GetAsync($"{Sinav("Vize")}/analiz/resmi-form");

        yanit.StatusCode.Should().Be(HttpStatusCode.OK);
        yanit.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("BIL301_VIZE_TF-BM-SBA-01.xlsx");
        using var kitap = new XLWorkbook(new MemoryStream(await yanit.Content.ReadAsByteArrayAsync()));
        kitap.Worksheets.Select(w => w.Name).Should().Equal("Analiz", "Liste", "İOK Kağıt");
        kitap.Worksheets.SelectMany(w => w.CellsUsed()).Should().NotContain(c => c.HasFormula);

        var analiz = kitap.Worksheet("Analiz");
        IXLCell Hucre(string metin) => analiz.CellsUsed().First(c => c.GetString() == metin);
        Hucre("Sınava Giren Öğrenci Sayısı").CellRight().GetValue<int>().Should().Be(a.Ozet.Giren);
        Hucre("Grup Sayısı").CellRight().GetValue<int>().Should().Be(a.Genel.KitapcikSayisi);
        Hucre("Soru Sayısı").CellRight(5).GetValue<int>().Should().Be(a.Genel.SoruSayisi);

        // Soru 1'in sınıf ortalaması: optik cevabı olanların kendi kitapçığındaki puanla aldığı puanın ortalaması.
        var optikli = a.Ogrenciler.Where(o => o.Cevaplar is not null).ToList();
        var s1 = optikli.Average(o => o.Cevaplar!.Single(c => c.SoruNo == 1).Alinan);
        kitap.Worksheet("Liste").Cell(4, 6).GetValue<decimal>().Should().Be(Math.Round(s1, 2, MidpointRounding.AwayFromZero));
        kitap.Worksheet("İOK Kağıt").Cell(4, 4).GetString().Should().Be($"İyi Kağıt ({optikli.Max(o => o.DuzeltilmisPuan):0} puan)");
        // Çoktan seçmelide her kağıt dört sütun: cevap, doğru, durum, puan.
        var iok = kitap.Worksheet("İOK Kağıt");
        iok.Cell(4, 12).GetString().Should().Be($"Kötü Kağıt ({optikli.Min(o => o.DuzeltilmisPuan):0} puan)");
        Enumerable.Range(4, 4).Select(c => iok.Cell(7, c).GetString()).Should().Equal("Cevap", "Doğru", "Durum", "Puan");
        var iyi = optikli.Where(o => o.DuzeltilmisPuan == optikli.Max(x => x.DuzeltilmisPuan)).OrderBy(o => o.OgrenciNo, StringComparer.Ordinal).First();
        var c1 = iyi.Cevaplar!.Single(c => c.SoruNo == 1);
        iok.Cell(8, 5).GetString().Should().Be(c1.DogruSiklar);
        iok.Cell(8, 6).GetString().Should().Be(c1.Dogru ? "D" : c1.Verilen == "-" ? "B" : "Y");
        iok.Cell(8, 7).GetValue<decimal>().Should().Be(c1.Alinan);

        // Analiz ekranı ve ayrı Excel: her gruptan 3 kağıt; geçersiz sayı reddedilir.
        var kagitlar = await GetAsync<IokKagitlariDto>($"{Sinav("Vize")}/analiz/kagitlar?kagit=3");
        kagitlar.Cevapli.Should().BeTrue();
        kagitlar.Iyi.Should().HaveCount(3);
        kagitlar.Iyi[0].OgrenciNo.Should().Be(iyi.OgrenciNo);
        kagitlar.Kotu.Select(k => k.Puan).Should().BeInAscendingOrder();
        kagitlar.Orta.Should().HaveCount(3);
        (await Istemci(_token).GetAsync($"{Sinav("Vize")}/analiz/kagitlar?kagit=11")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var ayri = await Istemci(_token).GetAsync($"{Sinav("Vize")}/analiz/kagitlar/excel?kagit=3");
        ayri.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("BIL301_VIZE_IOK_Kagitlar.xlsx");
        using var ayriKitap = new XLWorkbook(new MemoryStream(await ayri.Content.ReadAsByteArrayAsync()));
        ayriKitap.Worksheets.Select(w => w.Name).Should().Equal("İOK Kağıt");
        ayriKitap.Worksheet("İOK Kağıt").Cell(4, 4).GetString().Should().StartWith("İyi Kağıt 1 (");
        ayriKitap.Worksheet("İOK Kağıt").Cell(4, 4 + (8 * 4)).GetString().Should().StartWith("Kötü Kağıt 3 (");
    }

    [Fact]
    public async Task Resmi_form_listesi_ham_ve_duzeltilmis_puani_ayri_ek_kalemi_aciklar()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        var notlar = $"{Sinav("Vize")}/not-duzenleme";
        var t = await PostAsync<NotDuzenlemeDto>($"{notlar}/kalemler", new { ad = "Proje", tur = "AgirlikliNot", agirlik = 30 });
        var girenler = t.Ogrenciler.Where(o => o.Girdi).Take(2).ToList();
        await PutAsync<NotDuzenlemeDto>($"{notlar}/kalemler/{t.Kalemler[0].Id}/degerler", new
        {
            degerler = girenler.Select(o => new { ogrenciNo = o.OgrenciNo, deger = (decimal?)100 }).ToArray(),
        });
        await PostAsync<NotDuzenlemeDto>($"{notlar}/tamamla");
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel kavramlar", [1, 2, 3]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari/tamamla");
        var tablo = (await GetAsync<NotDuzenlemeDto>(notlar)).Ogrenciler.ToDictionary(o => o.OgrenciNo);

        using var kitap = new XLWorkbook(new MemoryStream(await Istemci(_token).GetByteArrayAsync($"{Sinav("Vize")}/analiz/resmi-form")));
        var liste = kitap.Worksheet("Liste");

        liste.Cell(2, 1).GetString().Should().StartWith("Düzeltilmiş puan ek not kalemlerini içerir: Proje %30.");
        liste.Cell(3, 4).GetString().Should().Be("Ham Puan");
        liste.Cell(3, 5).GetString().Should().Be("Düzeltilmiş Puan");
        var satir = liste.RowsUsed().Single(r => r.Cell(2).GetString() == girenler[0].OgrenciNo);
        var o = tablo[girenler[0].OgrenciNo];
        satir.Cell(4).GetValue<decimal>().Should().Be(o.HamPuan);
        satir.Cell(5).GetValue<decimal>().Should().Be(o.DuzeltilmisPuan);
        o.DuzeltilmisPuan.Should().NotBe(o.HamPuan, "Proje notu (100) düzeltilmiş puanı değiştirir");
        Enumerable.Range(6, Veri.SoruSayisi).Sum(c => satir.Cell(c).GetValue<decimal>()).Should().Be(o.HamPuan, "soru puanlarının toplamı ham puandır");
        kitap.Worksheet("Analiz").CellsUsed().Should().Contain(c => c.GetString() == "Ortalama, düz. puan (0–15 dahil)");
    }

    [Fact]
    public async Task Sinav_tarihi_tamamlanmis_sinavda_da_girilir_ve_raporlarda_gorunur()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        (await GetAsync<SinavDto>(Sinav("Vize"))).SinavTarihi.Should().BeNull();
        await EsleAsync("Vize");
        await PutAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari", new { ciktilar = new[] { Cikti(null, "Temel kavramlar", [1, 2, 3]) } });
        await PostAsync<OgrenmeCiktilariDto>($"{Sinav("Vize")}/ogrenme-ciktilari/tamamla");

        // Raporlarda tarih yokken boş / "-".
        using (var bos = new XLWorkbook(new MemoryStream(await Istemci(_token).GetByteArrayAsync($"{Sinav("Vize")}/analiz/resmi-form"))))
        {
            bos.Worksheet("Analiz").CellsUsed().First(c => c.GetString() == "Sınav Tarihi").CellRight(5).GetString().Should().BeEmpty();
        }

        var s = await PutAsync<SinavDto>($"{Sinav("Vize")}/tarih", new { sinavTarihi = "2026-11-14" });
        s.SinavTarihi.Should().Be(new DateOnly(2026, 11, 14));
        s.Durum.Should().Be(SinavDurumu.Tamamlandi, "tarih değişince sınav düzenlemeye açılmaz");

        var a = await GetAsync<SinavAnaliziDto>($"{Sinav("Vize")}/analiz");
        a.Genel.SinavTarihi.Should().Be(new DateOnly(2026, 11, 14));

        using (var form = new XLWorkbook(new MemoryStream(await Istemci(_token).GetByteArrayAsync($"{Sinav("Vize")}/analiz/resmi-form"))))
        {
            form.Worksheet("Analiz").CellsUsed().First(c => c.GetString() == "Sınav Tarihi").CellRight(5).GetString().Should().Be("14.11.2026");
        }

        using (var excel = new XLWorkbook(new MemoryStream(await Istemci(_token).GetByteArrayAsync($"{Sinav("Vize")}/analiz/excel"))))
        {
            excel.Worksheet("Özet").CellsUsed().First(c => c.GetString() == "Sınav tarihi").CellRight().GetString().Should().Be("14.11.2026");
        }

        var gecersiz = await Istemci(_token).PutAsJsonAsync($"{Sinav("Vize")}/tarih", new { sinavTarihi = "1999-12-31" });
        gecersiz.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await GetAsync<SinavDto>(Sinav("Vize"))).SinavTarihi.Should().Be(new DateOnly(2026, 11, 14));

        (await PutAsync<SinavDto>($"{Sinav("Vize")}/tarih", new { sinavTarihi = (string?)null })).SinavTarihi.Should().BeNull();
    }

    [Fact]
    public async Task Baska_hocanin_dersinde_sinav_tarihi_degistirilemez()
    {
        await GirisVeDersAsync();
        await PostAsync<SinavDto>($"/api/dersler/{_dersId}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" });
        await KullaniciEkleAsync("baska@selcuk.edu.tr", "BaskaSifre1");
        var baska = (await GirisAsync("baska@selcuk.edu.tr", "BaskaSifre1")).Token;

        var yanit = await Istemci(baska).PutAsJsonAsync($"{Sinav("Vize")}/tarih", new { sinavTarihi = "2026-11-14" });

        yanit.StatusCode.Should().BeOneOf(HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
        (await GetAsync<SinavDto>(Sinav("Vize"))).SinavTarihi.Should().BeNull();
    }

    [Fact]
    public async Task Baska_hocanin_dersinde_analiz_ve_ciktilar_yasak()
    {
        await GirisVeDersAsync();
        await DortAdimAsync("Vize");
        await KullaniciEkleAsync("diger@selcuk.edu.tr", "DigerSifre1");
        var diger = Istemci((await GirisAsync("diger@selcuk.edu.tr", "DigerSifre1")).Token);

        (await diger.GetAsync($"{Sinav("Vize")}/analiz")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await diger.GetAsync($"{Sinav("Vize")}/ogrenme-ciktilari")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await diger.GetAsync($"/api/dersler/{_dersId}/ogrenme-ciktilari")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await diger.PostAsync($"{Sinav("Vize")}/duzenlemeye-ac", null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
