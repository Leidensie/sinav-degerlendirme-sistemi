using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Analiz;
using Sds.Application.Dersler;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Puanlama;
using Sds.Application.Sinavlar;
using Sds.Domain.Sinavlar;
using Sds.IntegrationTests.Altyapi;
using Sds.OrnekVeri;

namespace Sds.IntegrationTests;

/// <summary>Açık uçlu sınav sihirbazı ve analizi uçtan uca (GEREKSINIMLER §8, §9.2, §7.6 son kısım), örnek veri üreticisinin dosyalarıyla.</summary>
public class AcikUcluTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly OrnekVeriSeti Veri = OrnekVeriUretici.Uret();
    private static readonly IReadOnlyDictionary<string, byte[]> Dosyalar = OrnekVeriYazici.Dosyalar(Veri);

    private string _token = string.Empty;
    private string _sinav = string.Empty;

    private string Acik => $"{_sinav}/acik-uclu";

    private async Task HazirlaAsync()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        var ders = await PostAsync<DersOzetiDto>("/api/dersler", new { kod = "BIL301", ad = "Veri Yapıları", yil = "2026-2027", donem = "Guz" });
        (await Istemci(_token).PostAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar", new { tur = "Final", format = "AcikUclu" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        _sinav = $"/api/dersler/{ders.Id}/sinavlar/Final";
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        if (!yanit.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        }

        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private async Task<T> GetAsync<T>(string yol) => await OkuAsync<T>(await Istemci(_token).GetAsync(yol));

    private async Task<T> PostAsync<T>(string yol, object? govde = null) =>
        await OkuAsync<T>(await Istemci(_token).PostAsJsonAsync(yol, govde ?? new { }, JsonAyarlari.Api));

    private async Task<T> PutAsync<T>(string yol, object govde) =>
        await OkuAsync<T>(await Istemci(_token).PutAsJsonAsync(yol, govde, JsonAyarlari.Api));

    private Task<HttpResponseMessage> YukleIstegiAsync(string yol, string dosyaAdi, byte[] icerik, int? degerSutunu = null)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", dosyaAdi);
        if (degerSutunu is { } d)
        {
            form.Add(new StringContent(d.ToString()), "degerSutunu");
        }

        return Istemci(_token).PostAsync(yol, form);
    }

    private async Task<DosyalarDto> ListeYukleAsync(string dosyaAdi, byte[]? icerik = null) =>
        await OkuAsync<DosyalarDto>(await YukleIstegiAsync($"{_sinav}/dosyalar/sinif-listesi", dosyaAdi, icerik ?? Dosyalar[dosyaAdi]));

    private async Task<PuanYuklemeSonucuDto> PuanYukleAsync(string dosyaAdi, byte[]? icerik = null) =>
        await OkuAsync<PuanYuklemeSonucuDto>(await YukleIstegiAsync($"{Acik}/puanlar/yukle", dosyaAdi, icerik ?? Dosyalar[dosyaAdi]));

    private Task<SoruYapisiDto> YapiKaydetAsync(int soru = 10, decimal maks = 100) =>
        PutAsync<SoruYapisiDto>($"{Acik}/soru-yapisi", new { soruSayisi = soru, maksPuan = maks, dinamikPuan = true });

    private async Task CiktilarVeTamamlaAsync(int[] oc1, int[] oc2)
    {
        await PostAsync<NotDuzenlemeDto>($"{_sinav}/not-duzenleme/tamamla");
        await PutAsync<OgrenmeCiktilariDto>($"{_sinav}/ogrenme-ciktilari", new
        {
            ciktilar = new[]
            {
                new { ogrenmeCiktisiId = (Guid?)null, aciklama = "Problemi modeller", sorular = oc1 },
                new { ogrenmeCiktisiId = (Guid?)null, aciklama = "Çözümü uygular", sorular = oc2 },
            },
        });
        (await PostAsync<OgrenmeCiktilariDto>($"{_sinav}/ogrenme-ciktilari/tamamla")).Sinav.TamamlananAdim.Should().Be(5);
    }

    [Fact]
    public async Task Bos_puanli_sinif_listesi_sablon_ve_soru_bazli_puanlarla_bes_adim_ve_analiz()
    {
        await HazirlaAsync();

        // Adım 1: gerçek biçimdeki liste, SINAVNOTU boş → puanlar 3. adımda.
        var dosyalar = await ListeYukleAsync("sinif-listesi.xlsx");
        dosyalar.Tamam.Should().BeTrue("açık uçluda optik yok");
        dosyalar.Sinav.TamamlananAdim.Should().Be(1);
        dosyalar.SinifListeleri.Single().Uyarilar.Should().Contain(u => u.Mesaj.StartsWith("Listedeki puan sütunu boş"));
        (await YukleIstegiAsync($"{_sinav}/dosyalar/optik", "optik.txt", Dosyalar["optik.txt"])).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Adım 2
        var yapi = await GetAsync<SoruYapisiDto>($"{Acik}/soru-yapisi");
        yapi.Kaydedildi.Should().BeFalse();
        yapi = await YapiKaydetAsync();
        yapi.Tamamlandi.Should().BeTrue();
        yapi.SoruPuanlari.Should().AllSatisfy(p => p.Should().Be(10));

        // Adım 3: tablo boş, şablon sınıf listesiyle dolu.
        var tablo = await GetAsync<NotYuklemeDto>($"{Acik}/puanlar");
        tablo.Ogrenciler.Should().HaveCount(110).And.OnlyContain(o => !o.Girdi);
        tablo.TamamlanmaHatalari.Should().Contain(h => h.StartsWith("Hiçbir öğrencinin puanı girilmedi"));
        var sablon = await Istemci(_token).GetAsync($"{Acik}/puanlar/sablon");
        sablon.EnsureSuccessStatusCode();
        using (var kitap = new XLWorkbook(await sablon.Content.ReadAsStreamAsync()))
        {
            var s = kitap.Worksheet(1);
            s.Row(1).CellsUsed().Select(c => c.GetString()).Should().Equal(
                new[] { "OGRENCINO", "ADSOYAD" }.Concat(Enumerable.Range(1, 10).Select(i => $"S{i}")).Append("SINAVNOTU"));
            s.Column(1).CellsUsed().Skip(1).Select(c => c.GetString()).Should().BeEquivalentTo(Veri.Ogrenciler.Select(o => o.No));
        }

        var yukleme = await PuanYukleAsync("acik-uclu-puanlar.xlsx");
        yukleme.Yazilan.Should().Be(108);
        yukleme.Girmedi.Should().Be(2, "boş ve GR hücreleri girmedi sayılır");
        yukleme.SoruSayisi.Should().Be(10);
        yukleme.ListedeOlmayanlar.Should().BeEmpty();
        tablo = yukleme.Tablo!;
        tablo.Giren.Should().Be(108);
        tablo.SoruBazli.Should().Be(108);
        tablo.TamamlanmaHatalari.Should().BeEmpty();
        tablo.Ogrenciler.Single(o => o.OgrenciNo == Veri.ToplamiHataliOgrenci.No).Uyarilar.Should().ContainSingle()
            .Which.Should().Contain("uyuşmuyor");
        foreach (var o in tablo.Ogrenciler.Where(o => o.Girdi))
        {
            o.HamPuan.Should().Be(PuanYuvarlama.TamSayiya(Veri.AcikUcluPuanlar[o.OgrenciNo]!.Sum()));
        }

        (await PostAsync<NotYuklemeDto>($"{Acik}/puanlar/tamamla")).Sinav.TamamlananAdim.Should().Be(3);

        // Adım 4–5: ortak bileşenler; kitapçık eşleştirmesi yok.
        var notlar = await GetAsync<NotDuzenlemeDto>($"{_sinav}/not-duzenleme");
        notlar.Ozet.Giren.Should().Be(108);
        var adim5 = await GetAsync<OgrenmeCiktilariDto>($"{_sinav}/ogrenme-ciktilari");
        int[] oc1 = [1, 2, 3, 4, 5];
        int[] oc2 = [4, 5, 6, 7, 8, 9, 10];
        await CiktilarVeTamamlaAsync(oc1, oc2);
        adim5.KitapcikEslemesiGerekli.Should().BeFalse();

        // Analiz: çıktı başarıları örnek veriden bağımsız hesapla aynı.
        var a = await GetAsync<AcikUcluAnaliziDto>($"{Acik}/analiz");
        a.SoruBazliPuanYok.Should().BeFalse();
        a.SoruBazliOgrenciSayisi.Should().Be(108);
        a.Ozet.Giren.Should().Be(108);
        a.Sorular.Should().HaveCount(10);
        var girenler = Veri.AcikUcluPuanlar.Values.OfType<decimal[]>().ToList();
        decimal Basari(decimal[] p, int[] sorular) => sorular.Sum(s => p[s - 1]) / (sorular.Length * 10m) * 100;
        a.Ciktilar[0].Ortalama.Should().BeApproximately(girenler.Average(p => Basari(p, oc1)), 0.0000001m);
        a.Ciktilar[1].Ortalama.Should().BeApproximately(girenler.Average(p => Basari(p, oc2)), 0.0000001m);
        a.Ciktilar[0].UlasanSayisi.Should().Be(girenler.Count(p => Basari(p, oc1) >= 50));
        a.Sorular[0].Ortalama.Should().BeApproximately(girenler.Average(p => p[0]), 0.0000001m);
        a.Sorular[3].Ciktilar.Should().Equal("ÖÇ1", "ÖÇ2");

        var cs = await Istemci(_token).GetAsync($"{_sinav}/analiz");
        cs.StatusCode.Should().Be(HttpStatusCode.BadRequest, "açık uçlu sınavda çoktan seçmeli analiz açılmaz");
        (await Istemci(_token).GetAsync($"{Acik}/analiz/excel")).StatusCode.Should().Be(HttpStatusCode.OK);

        // Resmi form (TF-BM-SBA-01): soru ortalamaları analizle aynı, İOK başlıkları hesaplanmış puanla, formül yok.
        var form = await Istemci(_token).GetAsync($"{_sinav}/analiz/resmi-form");
        form.StatusCode.Should().Be(HttpStatusCode.OK);
        using var fk = new XLWorkbook(new MemoryStream(await form.Content.ReadAsByteArrayAsync()));
        fk.Worksheets.Select(w => w.Name).Should().Equal("Analiz", "Liste", "İOK Kağıt");
        fk.Worksheet("Liste").Cell(4, 5).GetValue<decimal>().Should().Be(Math.Round(a.Sorular[0].Ortalama!.Value, 2, MidpointRounding.AwayFromZero));
        fk.Worksheet("Liste").Cell(4, 4).GetValue<decimal>().Should().Be(Math.Round(a.Ozet.Ortalama!.Value, 2, MidpointRounding.AwayFromZero));
        var enYuksek = a.Ogrenciler.Max(o => o.DuzeltilmisPuan);
        fk.Worksheet("İOK Kağıt").Cell(4, 4).GetString().Should().Be($"İyi Kağıt ({enYuksek:0} puan)");
        fk.Worksheets.SelectMany(w => w.CellsUsed()).Should().NotContain(c => c.HasFormula);
    }

    [Fact]
    public async Task Puanli_sinif_listesinden_puanlar_birinci_adimda_alinir()
    {
        await HazirlaAsync();

        var dosyalar = await ListeYukleAsync("acik-uclu-puanlar.xlsx");

        dosyalar.SinifListeleri.Single().Uyarilar.Should().Contain(u => u.Mesaj == "Listedeki puanlar alındı: 108 öğrencinin puanı var, soru bazlı (10 soru).");
        (await GetAsync<SoruYapisiDto>($"{Acik}/soru-yapisi")).SoruSayisi.Should().Be(10, "soru sayısı listedeki S sütunlarından önerilir");
        await YapiKaydetAsync();
        var tablo = await GetAsync<NotYuklemeDto>($"{Acik}/puanlar");
        tablo.Giren.Should().Be(108);
        tablo.Ogrenciler.Where(o => o.Girdi).Should().OnlyContain(o => o.Kaynak == PuanKaynagi.SinifListesi);
    }

    [Fact]
    public async Task Yalniz_toplam_puanla_cikti_basarisi_hesaplanamadi_sifir_gosterilmez()
    {
        await HazirlaAsync();
        await ListeYukleAsync("sinif-listesi.xlsx");
        await YapiKaydetAsync();
        var yukleme = await PuanYukleAsync("acik-uclu-yalniz-puan.xlsx");
        yukleme.Tablo!.SoruBazli.Should().Be(0);
        await PostAsync<NotYuklemeDto>($"{Acik}/puanlar/tamamla");
        await CiktilarVeTamamlaAsync([1, 2], [3]);

        var a = await GetAsync<AcikUcluAnaliziDto>($"{Acik}/analiz");

        a.SoruBazliPuanYok.Should().BeTrue();
        a.Ciktilar.Should().OnlyContain(c => c.Ortalama == null && c.UlasanOrani == null);
        a.Ozet.Giren.Should().Be(108);
        var excel = await Istemci(_token).GetAsync($"{Acik}/analiz/excel");
        using var kitap = new XLWorkbook(await excel.Content.ReadAsStreamAsync());
        kitap.Worksheet("Öğrenme Çıktıları").Cell(2, 5).GetString().Should().Be("Soru bazlı puan olmadığı için hesaplanamadı");
    }

    [Fact]
    public async Task Listede_olmayan_numara_alinmaz_tam_puani_asan_puan_ileri_gecirmez_elle_duzeltilebilir()
    {
        await HazirlaAsync();
        await ListeYukleAsync("sinif-listesi.xlsx");
        await YapiKaydetAsync(soru: 2, maks: 20);
        var (bir, iki) = (Veri.Ogrenciler[0], Veri.Ogrenciler[1]);
        byte[] dosya;
        using (var kitap = new XLWorkbook())
        {
            var s = kitap.AddWorksheet("Puanlar");
            object?[][] satirlar =
            [
                ["OGRENCINO", "ADSOYAD", "S1", "S2", "SINAVNOTU"],
                [bir.No, bir.AdSoyad, 7.5, 12, null],
                [iki.No, iki.AdSoyad, 0, 0, 0],
                ["249999999", "LİSTEDE YOK", 5, 5, 10],
            ];
            for (var r = 0; r < satirlar.Length; r++)
            {
                for (var c = 0; c < satirlar[r].Length; c++)
                {
                    s.Cell(r + 1, c + 1).Value = satirlar[r][c] switch
                    {
                        null => Blank.Value,
                        string m => m,
                        var d => Convert.ToDouble(d),
                    };
                }
            }

            using var akis = new MemoryStream();
            kitap.SaveAs(akis);
            dosya = akis.ToArray();
        }

        var yukleme = await PuanYukleAsync("puanlar.xlsx", dosya);

        yukleme.Yazilan.Should().Be(2);
        yukleme.ListedeOlmayanlar.Should().ContainSingle().Which.Should().BeEquivalentTo(new { SatirNo = 4, OgrenciNo = "249999999" });
        yukleme.Uyarilar.Should().Contain(u => u.Mesaj.Contains("sınıf listesinde yok") && u.Mesaj.Contains("249999999 (satır 4)"));
        var satir = yukleme.Tablo!.Ogrenciler.Single(o => o.OgrenciNo == bir.No);
        satir.Hatalar.Should().Equal("Satır 2: S2 puanı (12) sorunun tam puanını (10) aşıyor.");
        yukleme.Tablo.Ogrenciler.Single(o => o.OgrenciNo == iki.No).Should().BeEquivalentTo(new { Girdi = true, HamPuan = 0m });

        var ileri = await Istemci(_token).PostAsJsonAsync($"{Acik}/puanlar/tamamla", new { });
        ileri.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ileri.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("S2 puanı (12)");

        var elle = await PutAsync<NotYuklemeDto>($"{Acik}/puanlar/elle", new { ogrenciNo = bir.No, soruPuanlari = new decimal?[] { 7.5m, 9 } });
        elle.Ogrenciler.Single(o => o.OgrenciNo == bir.No).Should().BeEquivalentTo(new { HamPuan = 17m, Kaynak = PuanKaynagi.Elle });
        elle.TamamlanmaHatalari.Should().BeEmpty();
        (await PostAsync<NotYuklemeDto>($"{Acik}/puanlar/tamamla")).Tamamlandi.Should().BeTrue();
    }

    [GercekVeriFact]
    public async Task Gercek_sinif_listesiyle_puan_sutunu_bos_uyarisi_verilir_sablon_dolu_iner()
    {
        await HazirlaAsync();

        var dosyalar = await ListeYukleAsync("Sinif_Listesi.xlsx", await File.ReadAllBytesAsync(GercekVeri.Yol(GercekVeri.SinifListesi)));

        dosyalar.OgrenciSayisi.Should().Be(17);
        dosyalar.SinifListeleri.Single().Uyarilar.Should().Contain(u => u.Mesaj.StartsWith("Listedeki puan sütunu boş"));
        await YapiKaydetAsync(soru: 5);
        var sablon = await Istemci(_token).GetAsync($"{Acik}/puanlar/sablon");
        using var kitap = new XLWorkbook(await sablon.Content.ReadAsStreamAsync());
        kitap.Worksheet(1).Column(1).CellsUsed().Should().HaveCount(18);
        kitap.Worksheet(1).Row(1).CellsUsed().Select(c => c.GetString()).Should().Equal("OGRENCINO", "ADSOYAD", "S1", "S2", "S3", "S4", "S5", "SINAVNOTU");
    }
}
