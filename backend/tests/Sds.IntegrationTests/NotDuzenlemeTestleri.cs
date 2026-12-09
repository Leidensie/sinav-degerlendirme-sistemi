using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Dersler;
using Sds.Application.Eslestirme;
using Sds.Application.Puanlama;
using Sds.Application.Sinavlar;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;
using Sds.OrnekVeri;

namespace Sds.IntegrationTests;

/// <summary>Çoktan seçmeli sihirbazın 4. adımı (not düzenleme), örnek veri üreticisinin dosyalarıyla (GEREKSINIMLER §7.4, §16 madde 10).</summary>
public class NotDuzenlemeTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly OrnekVeriSeti Veri = OrnekVeriUretici.Uret();
    private static readonly IReadOnlyDictionary<string, byte[]> Dosyalar = OrnekVeriYazici.Dosyalar(Veri);

    private string _token = string.Empty;
    private string _sinav = string.Empty;
    private Guid _dersId;

    private string Notlar => $"{_sinav}/not-duzenleme";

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

    private async Task DosyaYukleAsync(string tur, string dosyaAdi)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(Dosyalar[dosyaAdi]);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", dosyaAdi);
        await OkuAsync<DosyalarDto>(await Istemci(_token).PostAsync($"{_sinav}/dosyalar/{tur}", form));
    }

    /// <summary>Öneriler onaylanır, eşleşmeyen kalmaz; kaydedilince 108 öğrenci girdi, 2 girmedi.</summary>
    private async Task EslestirmeyiKaydetAsync()
    {
        var e = await GetAsync<EslestirmeDto>($"{_sinav}/eslestirme");
        if (e.Oneriler.Count > 0)
        {
            await PostAsync<EslestirmeDto>($"{_sinav}/eslestirme/eslestir", new
            {
                kaynak = "Oneri",
                ciftler = e.Oneriler.Select(o => new { optikId = o.OptikId, listeId = o.ListeId }).ToArray(),
            });
        }

        (await PostAsync<EslestirmeDto>($"{_sinav}/eslestirme/tamamla")).Tamamlandi.Should().BeTrue();
    }

    private async Task UcAdimiTamamlaAsync()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        var ders = await PostAsync<DersOzetiDto>("/api/dersler", new { kod = "BIL301", ad = "Veri Yapıları", yil = "2026-2027", donem = "Guz" });
        _dersId = ders.Id;
        await PostAsync<SinavDto>($"/api/dersler/{ders.Id}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" });
        _sinav = $"/api/dersler/{ders.Id}/sinavlar/Vize";

        await DosyaYukleAsync("optik", "optik.txt");
        await DosyaYukleAsync("sinif-listesi", "sinif-listesi-sube-1.xlsx");
        await DosyaYukleAsync("sinif-listesi", "sinif-listesi-sube-2.xlsx");
        await PutAsync<CevapAnahtariDto>($"{_sinav}/cevap-anahtari", new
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
        await PostAsync<CevapAnahtariDto>($"{_sinav}/cevap-anahtari/tamamla");
        await EslestirmeyiKaydetAsync();
    }

    /// <summary>Optik satırından bağımsız olarak hesaplanan beklenen ham puan: her doğru 4 puan (25 soru).</summary>
    private static decimal BeklenenHam(OrnekOgrenci o)
    {
        var satir = Veri.OptikSatirlari.Single(s => s.Ogrenci == o);
        var anahtar = satir.Kitapcik == 'B' ? Veri.AnahtarB : Veri.AnahtarA;
        return satir.Cevaplar.Take(Veri.SoruSayisi).Where((c, i) => char.ToUpperInvariant(c) == anahtar[i]).Count() * 4;
    }

    private async Task<EkNotYuklemeSonucuDto> ExcelYukleAsync(byte[] icerik, params (string Ad, string Deger)[] alanlar)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", "proje-notlari.xlsx");
        foreach (var (ad, deger) in alanlar)
        {
            form.Add(new StringContent(deger), ad);
        }

        return await OkuAsync<EkNotYuklemeSonucuDto>(await Istemci(_token).PostAsync($"{Notlar}/excel-yukle", form));
    }

    [Fact]
    public async Task Ham_puan_her_ogrencinin_kitapcik_anahtariyla_hesaplanir()
    {
        await UcAdimiTamamlaAsync();

        var t = await GetAsync<NotDuzenlemeDto>(Notlar);

        t.Hazir.Should().BeTrue();
        t.Ogrenciler.Should().HaveCount(110);
        t.Ozet.Toplam.Should().Be(110);
        t.Ozet.Giren.Should().Be(108);
        foreach (var o in Veri.Ogrenciler.Except(Veri.Girmeyenler))
        {
            var satir = t.Ogrenciler.Single(s => s.OgrenciNo == o.No);
            satir.HamPuan.Should().Be(BeklenenHam(o), $"{o.No} numaralı öğrencinin ham puanı");
            satir.DuzeltilmisPuan.Should().Be(satir.HamPuan);
        }

        t.Ogrenciler.Where(s => s.Durum == OgrenciDurumu.Girmedi).Select(s => s.OgrenciNo)
            .Should().BeEquivalentTo(Veri.Girmeyenler.Select(g => g.No));
        t.Ogrenciler.Where(s => s.Durum == OgrenciDurumu.Girmedi).Should().OnlyContain(s => s.DuzeltilmisPuan == SinavOgrencisi.GirmediPuani);
        var girenler = t.Ogrenciler.Where(s => s.Durum == OgrenciDurumu.Girdi).Select(s => s.HamPuan).ToList();
        t.Ozet.Ortalama.Should().Be(girenler.Average());
        t.Ozet.EnYuksek.Should().Be(girenler.Max());
    }

    [Fact]
    public async Task Proje_ve_sunum_kalemleri_ayri_sutunlarda_tutulur_nota_yansir_ve_eslestirme_yeniden_kaydedilince_korunur()
    {
        await UcAdimiTamamlaAsync();

        // Proje (%30, ağırlıklı): Excel'den yeni kalem olarak
        var yukleme = await ExcelYukleAsync(
            Dosyalar["proje-notlari.xlsx"], ("yeniKalemAdi", "Proje"), ("yeniKalemTuru", "AgirlikliNot"), ("yeniKalemAgirligi", "30"));
        yukleme.SutunSecimiGerekli.Should().BeFalse();
        yukleme.KalemAdi.Should().Be("Proje");
        yukleme.Yazilan.Should().Be(108);
        yukleme.Girmeyen.Should().Be(0);
        yukleme.ListedeOlmayanlar.Should().ContainSingle().Which.OgrenciNo.Should().Be("249999999");
        var proje = yukleme.Tablo!.Kalemler.Single();
        proje.Tur.Should().Be(EkNotTuru.AgirlikliNot);
        proje.Agirlik.Should().Be(30);

        // Sunum (+ek puan): tablodan; biri ceza
        var t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/kalemler", new { ad = "Sunum", tur = "EkPuan" });
        var sunum = t.Kalemler.Single(k => k.Ad == "Sunum");
        sunum.DegerEnAz.Should().Be(-100);
        var (birinci, ikinci, ucuncu) = (Veri.Ogrenciler[0], Veri.Ogrenciler[1], Veri.Ogrenciler[2]);
        t = await PutAsync<NotDuzenlemeDto>($"{Notlar}/kalemler/{sunum.Id}/degerler", new
        {
            degerler = new[] { new { ogrenciNo = birinci.No, deger = (decimal?)10 }, new { ogrenciNo = ikinci.No, deger = (decimal?)-5 } },
        });

        // Elle düzeltme
        t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/elle-duzeltme", new { ogrenciNo = ucuncu.No, alan = "DuzeltilmisPuan", yeniPuan = 77, aciklama = "İtiraz" });

        decimal Beklenen(OrnekOgrenci o, decimal sunumPuani) => Sds.Domain.Sinavlar.PuanYuvarlama.TamSayiya(
            Math.Clamp(BeklenenHam(o) * 0.7m + Veri.ProjeNotlari.Single(p => p.No == o.No).Not * 0.3m + sunumPuani, 0, 100));
        var once = t.Ogrenciler.ToDictionary(s => s.OgrenciNo);
        once[birinci.No].Kalemler[proje.Id].Should().Be(Veri.ProjeNotlari.Single(p => p.No == birinci.No).Not);
        once[birinci.No].Kalemler[sunum.Id].Should().Be(10);
        once[birinci.No].DuzeltilmisPuan.Should().Be(Beklenen(birinci, 10));
        once[ikinci.No].DuzeltilmisPuan.Should().Be(Beklenen(ikinci, -5));
        once[ucuncu.No].DuzeltilmisElle.Should().BeTrue();
        once[ucuncu.No].DuzeltilmisPuan.Should().Be(77);

        t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/tamamla");
        t.Tamamlandi.Should().BeTrue();
        t.Sinav.TamamlananAdim.Should().Be(4);
        (await GetAsync<DersDetayDto>($"/api/dersler/{_dersId}")).Sinavlar.Single(s => s.Tur == Sds.Domain.Dersler.SinavTuru.Vize)
            .TamamlananAdim.Should().Be(4);

        // ---- Aşama 4'teki sorun: 3. adıma dönülüp eşleştirme değiştirilir, sınıf listesi yeniden yüklenir, yeniden kaydedilir ----
        var eskiIdler = await OgrenciIdleriAsync();
        var e = await GetAsync<EslestirmeDto>($"{_sinav}/eslestirme");
        var bos = e.Optik.First(o => o.NumaraBos);
        await PostAsync<EslestirmeDto>($"{_sinav}/eslestirme/coz", new { optikId = bos.Id });
        (await GetAsync<NotDuzenlemeDto>(Notlar)).Hazir.Should().BeFalse();
        await Istemci(_token).DeleteAsync($"{_sinav}/dosyalar/sinif-listesi/2");
        await DosyaYukleAsync("sinif-listesi", "sinif-listesi-sube-2.xlsx");
        await EslestirmeyiKaydetAsync();

        (await OgrenciIdleriAsync()).Should().NotIntersectWith(eskiIdler, "sınav öğrencileri baştan oluştu");
        var sonra = await GetAsync<NotDuzenlemeDto>(Notlar);
        sonra.Tamamlandi.Should().BeFalse("4. adımın yalnızca onayı düşer");
        sonra.Sinav.TamamlananAdim.Should().Be(3);
        sonra.Kalemler.Select(k => (k.Id, k.Ad, k.Tur, k.Agirlik)).Should().Equal(t.Kalemler.Select(k => (k.Id, k.Ad, k.Tur, k.Agirlik)));
        sonra.Ogrenciler.Select(s => (s.OgrenciNo, s.HamPuan, s.DuzeltilmisPuan, s.DuzeltilmisElle, Proje: s.Kalemler[proje.Id], Sunum: s.Kalemler[sunum.Id]))
            .Should().BeEquivalentTo(t.Ogrenciler.Select(s => (s.OgrenciNo, s.HamPuan, s.DuzeltilmisPuan, s.DuzeltilmisElle, Proje: s.Kalemler[proje.Id], Sunum: s.Kalemler[sunum.Id])));
        sonra.Ozet.Should().Be(t.Ozet);

        var gecmis = await GetAsync<List<ElleDuzeltmeDto>>($"{Notlar}/gecmis/{ucuncu.No}");
        gecmis.Should().ContainSingle();
        gecmis[0].YeniPuan.Should().Be(77);
        gecmis[0].Aciklama.Should().Be("İtiraz");
        gecmis[0].Kullanici.Should().Be("Test Kullanıcısı");
    }

    private async Task<List<Guid>> OgrenciIdleriAsync()
    {
        await using var scope = Fabrika.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<SdsDbContext>().Set<SinavOgrencisi>().Select(o => o.Id).ToListAsync();
    }

    [Fact]
    public async Task Excel_yuklemesi_mevcut_kaleme_yazilabilir_hicbir_satir_eslesmezse_kalem_acilmaz()
    {
        await UcAdimiTamamlaAsync();
        var t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/kalemler", new { ad = "Ödev", tur = "AgirlikliNot", agirlik = 20 });
        var odev = t.Kalemler.Single();

        var yukleme = await ExcelYukleAsync(Dosyalar["proje-notlari.xlsx"], ("kalemId", odev.Id.ToString()));
        yukleme.KalemId.Should().Be(odev.Id);
        yukleme.Tablo!.Kalemler.Should().ContainSingle().Which.DegerSayisi.Should().Be(108);

        // Sınıf listesinde hiç olmayan numaralar
        var yabanci = Excel(("111111111", "YABANCI BİR", 50m), ("222222222", "YABANCI İKİ", 60m));
        var hata = await Istemci(_token).PostAsync($"{Notlar}/excel-yukle", Form(yabanci, ("yeniKalemAdi", "Quiz"), ("yeniKalemTuru", "EkPuan")));
        hata.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await hata.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("Dosyadaki numaraların hiçbiri");
        (await GetAsync<NotDuzenlemeDto>(Notlar)).Kalemler.Should().ContainSingle();
    }

    [Fact]
    public async Task Excel_yuklemesinde_araligin_disindaki_satir_raporlanir_digerleri_yazilir()
    {
        await UcAdimiTamamlaAsync();
        var (a, b) = (Veri.Ogrenciler[0], Veri.Ogrenciler[1]);

        var yukleme = await ExcelYukleAsync(
            Excel((a.No, a.AdSoyad, -5m), (b.No, b.AdSoyad, 150m)), ("yeniKalemAdi", "Ceza"), ("yeniKalemTuru", "EkPuan"));

        yukleme.Yazilan.Should().Be(1);
        yukleme.Hatalar.Should().ContainSingle().Which.Satir.Should().Be(3);
        var satir = yukleme.Tablo!.Ogrenciler.Single(s => s.OgrenciNo == a.No);
        satir.DuzeltilmisPuan.Should().Be(Math.Max(0, satir.HamPuan - 5));
    }

    [Fact]
    public async Task Gecersiz_degerler_reddedilir_ve_adim_eslestirmeden_once_kapalidir()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        var ders = await PostAsync<DersOzetiDto>("/api/dersler", new { kod = "BIL302", ad = "Algoritmalar", yil = "2026-2027", donem = "Guz" });
        await PostAsync<SinavDto>($"/api/dersler/{ders.Id}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" });
        _sinav = $"/api/dersler/{ders.Id}/sinavlar/Vize";

        var kapali = await GetAsync<NotDuzenlemeDto>(Notlar);
        kapali.Hazir.Should().BeFalse();
        (await Istemci(_token).PostAsJsonAsync($"{Notlar}/kalemler", new { ad = "Sunum", tur = "EkPuan" }, JsonAyarlari.Api))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        await DosyaYukleAsync("optik", "optik.txt");
        await DosyaYukleAsync("sinif-listesi", "sinif-listesi.xlsx");
        await PutAsync<CevapAnahtariDto>($"{_sinav}/cevap-anahtari", new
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
        await PostAsync<CevapAnahtariDto>($"{_sinav}/cevap-anahtari/tamamla");
        await EslestirmeyiKaydetAsync();

        var t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/kalemler", new { ad = "Proje", tur = "AgirlikliNot", agirlik = 70 });
        var asiri = await Istemci(_token).PostAsJsonAsync($"{Notlar}/kalemler", new { ad = "Ödev", tur = "AgirlikliNot", agirlik = 40 }, JsonAyarlari.Api);
        asiri.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await asiri.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Be("Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %110).");

        var no = t.Ogrenciler.First(s => s.Durum == OgrenciDurumu.Girdi).OgrenciNo;
        var aralik = await Istemci(_token).PutAsJsonAsync(
            $"{Notlar}/kalemler/{t.Kalemler[0].Id}/degerler", new { degerler = new[] { new { ogrenciNo = no, deger = 120 } } }, JsonAyarlari.Api);
        aralik.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var girmeyen = t.Ogrenciler.First(s => s.Durum == OgrenciDurumu.Girmedi).OgrenciNo;
        var aciklamasiz = await Istemci(_token).PostAsJsonAsync(
            $"{Notlar}/elle-duzeltme", new { ogrenciNo = girmeyen, alan = "HamPuan", yeniPuan = 50 }, JsonAyarlari.Api);
        aciklamasiz.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await aciklamasiz.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("Sınava girmedi görünen öğrenciye puan girerken açıklama zorunludur");
    }

    [Fact]
    public async Task Girmedi_gorunen_ogrenciye_aciklamayla_girilen_puan_onu_girdi_sayar_ve_gecmise_yazilir()
    {
        await UcAdimiTamamlaAsync();
        var girmeyen = Veri.Girmeyenler[0].No;
        var once = await GetAsync<NotDuzenlemeDto>(Notlar);
        once.Ozet.Giren.Should().Be(108);

        var t = await PostAsync<NotDuzenlemeDto>(
            $"{Notlar}/elle-duzeltme", new { ogrenciNo = girmeyen, alan = "HamPuan", yeniPuan = 64, aciklama = "Optik kağıdı okunamadı" });

        var satir = t.Ogrenciler.Single(s => s.OgrenciNo == girmeyen);
        satir.Durum.Should().Be(OgrenciDurumu.Girmedi);
        satir.Girdi.Should().BeTrue();
        satir.ElleGirdi.Should().BeTrue();
        satir.HamPuan.Should().Be(64);
        satir.DuzeltilmisPuan.Should().Be(64);
        t.Ozet.Giren.Should().Be(109);
        t.Ozet.Toplam.Should().Be(110);
        var puanlar = t.Ogrenciler.Where(s => s.Girdi).Select(s => s.DuzeltilmisPuan).ToList();
        t.Ozet.Ortalama.Should().Be(puanlar.Average());

        var gecmis = await GetAsync<List<ElleDuzeltmeDto>>($"{Notlar}/gecmis/{girmeyen}");
        gecmis.Should().ContainSingle();
        gecmis[0].EskiPuan.Should().BeNull();
        gecmis[0].YeniPuan.Should().Be(64);
        gecmis[0].Aciklama.Should().Be("Optik kağıdı okunamadı");
        gecmis[0].GirmeyeneGirildi.Should().BeTrue();
        gecmis[0].Kullanici.Should().Be("Test Kullanıcısı");

        using (var kitap = new XLWorkbook(new MemoryStream(await (await Istemci(_token).GetAsync($"{Notlar}/excel")).Content.ReadAsByteArrayAsync())))
        {
            var r = kitap.Worksheet("Notlar").RowsUsed().First(x => x.Cell(2).GetString() == girmeyen);
            r.Cell(5).GetDouble().Should().Be(64);
            r.Cell(6).GetDouble().Should().Be(64);
            r.Cell(7).GetString().Should().Be("CC", "64 varsayılan şemada CC");
            r.Cell(8).GetString().Should().Be("Girdi (elle)");
            r.Cell(9).GetString().Should().Contain("puan elle girildi");
        }

        // 3. adım yeniden kaydedilince de girmiş sayılmaya devam eder; puan kaldırılınca yeniden girmedi olur.
        await PostAsync<EslestirmeDto>($"{_sinav}/eslestirme/sifirla");
        await EslestirmeyiKaydetAsync();
        (await GetAsync<NotDuzenlemeDto>(Notlar)).Ozet.Giren.Should().Be(109);
        t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/elle-duzeltme", new { ogrenciNo = girmeyen, alan = "HamPuan", yeniPuan = (int?)null });
        t.Ogrenciler.Single(s => s.OgrenciNo == girmeyen).Girdi.Should().BeFalse();
        t.Ogrenciler.Single(s => s.OgrenciNo == girmeyen).Harf.Should().BeNull("girmeyen öğrencinin harf notu yok");
        t.Ozet.Giren.Should().Be(108);
    }

    [Fact]
    public async Task Excel_ciktisinda_her_kalem_ayri_sutundur_sablon_tum_ogrencileri_icerir()
    {
        await UcAdimiTamamlaAsync();
        await PostAsync<NotDuzenlemeDto>($"{Notlar}/kalemler", new { ad = "Proje", tur = "AgirlikliNot", agirlik = 30 });
        var t = await PostAsync<NotDuzenlemeDto>($"{Notlar}/kalemler", new { ad = "Bonus", tur = "EkPuan" });
        var ilk = t.Ogrenciler.First(s => s.Durum == OgrenciDurumu.Girdi);
        await PutAsync<NotDuzenlemeDto>($"{Notlar}/kalemler/{t.Kalemler[1].Id}/degerler", new { degerler = new[] { new { ogrenciNo = ilk.OgrenciNo, deger = 5 } } });

        var yanit = await Istemci(_token).GetAsync($"{Notlar}/excel");
        yanit.StatusCode.Should().Be(HttpStatusCode.OK);
        yanit.Content.Headers.ContentDisposition!.FileName.Should().Contain("BIL301_VIZE_Notlar.xlsx");
        using (var kitap = new XLWorkbook(new MemoryStream(await yanit.Content.ReadAsByteArrayAsync())))
        {
            var s = kitap.Worksheet("Notlar");
            var basliklar = s.Row(4).CellsUsed().Select(c => c.GetString()).ToList();
            basliklar.Should().Equal("Sıra", "Öğrenci No", "Ad Soyad", "Kitapçık", "Ham Puan", "Proje (%30)", "Bonus (ek puan)", "Düzeltilmiş Puan", "Harf Notu", "Durum", "Açıklama");
            var satir = s.RowsUsed().First(r => r.Cell(2).GetString() == ilk.OgrenciNo);
            satir.Cell(7).GetDouble().Should().Be(5);
            var duzeltilmis = (decimal)satir.Cell(8).GetDouble();
            satir.Cell(9).GetString().Should().Be(Sds.Domain.Notlandirma.HarfNotuKurali.Harf(Sds.Domain.Notlandirma.HarfNotuSemasi.Varsayilan, duzeltilmis));
            s.Column(2).CellsUsed().Count(c => c.Address.RowNumber > 4 && c.GetString().Length == 9 && c.GetString().All(char.IsAsciiDigit)).Should().Be(110);
            s.CellsUsed().Should().Contain(c => c.GetString() == "Standart sapma");
        }

        var sablon = await Istemci(_token).GetAsync($"{Notlar}/sablon");
        using var sablonKitabi = new XLWorkbook(new MemoryStream(await sablon.Content.ReadAsByteArrayAsync()));
        var sayfa = sablonKitabi.Worksheets.First();
        sayfa.Row(1).CellsUsed().Select(c => c.GetString()).Should().Equal("OGRENCINO", "ADSOYAD", "SINAVNOTU");
        sayfa.RowsUsed().Count().Should().Be(111);
    }

    [Fact]
    public async Task Baska_ogretim_uyesi_not_duzenleme_uclarina_erisemez()
    {
        await UcAdimiTamamlaAsync();
        await KullaniciEkleAsync("baska@selcuk.edu.tr", "BaskaSifre1", Rol.OgretimUyesi | Rol.Admin);
        var baska = (await GirisAsync("baska@selcuk.edu.tr", "BaskaSifre1")).Token;

        (await Istemci(baska).GetAsync(Notlar)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"{Notlar}/excel")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).PostAsJsonAsync($"{Notlar}/kalemler", new { ad = "X", tur = "EkPuan" }, JsonAyarlari.Api))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    private static byte[] Excel(params (string No, string Ad, decimal Not)[] satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Notlar");
        s.Cell(1, 1).Value = "OGRENCINO";
        s.Cell(1, 2).Value = "ADSOYAD";
        s.Cell(1, 3).Value = "SINAVNOTU";
        for (var i = 0; i < satirlar.Length; i++)
        {
            s.Cell(i + 2, 1).Value = satirlar[i].No;
            s.Cell(i + 2, 2).Value = satirlar[i].Ad;
            s.Cell(i + 2, 3).Value = satirlar[i].Not;
        }

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    private static MultipartFormDataContent Form(byte[] icerik, params (string Ad, string Deger)[] alanlar)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", "notlar.xlsx");
        foreach (var (ad, deger) in alanlar)
        {
            form.Add(new StringContent(deger), ad);
        }

        return form;
    }
}
