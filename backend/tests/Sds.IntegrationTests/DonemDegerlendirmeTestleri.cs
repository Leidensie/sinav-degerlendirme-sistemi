using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Sds.Application.Analiz;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.DonemDegerlendirme;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Puanlama;
using Sds.Application.Sinavlar;
using Sds.Domain.Ayarlar;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Notlandirma;
using Sds.Infrastructure.Veritabani;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>
/// Dönem değerlendirmesi uçtan uca (GEREKSINIMLER §9.4, §10, kabul ölçütleri 5, 6, 9). Sınavlar puanlı sınıf listesiyle açık uçlu girilir.
/// Elle hesaplanmış örnek (Vize %40, Final %60):
/// <code>
/// No         Vize  Final  Büt  Ağırlıklı                 Harf  Durum
/// 240000001  50    70     –    20 + 42 = 62              CC    Geçti
/// 240000002  40    30     75   16 + 45 = 61 (büt etkin)  CC    Geçti
/// 240000003  63    52     –    25,2 + 31,2 = 56,4 → 56   DC    Şartlı (GANO 2,60 → Geçti, 2,40 → Kaldı)
/// 240000004  90    –      –    36                        FF    Kaldı
/// 240000005  –     –      –    0                         FF    Sınavlara girmedi
/// 240000006  (vize listesinde yok) 80  48                FF    Kaldı, eksik liste uyarısı
/// </code>
/// </summary>
public class DonemDegerlendirmeTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private string _token = string.Empty;
    private Guid _dersId;

    private string Donem => $"/api/dersler/{_dersId}/donem-degerlendirme";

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

    private Task<HttpResponseMessage> YukleAsync(string yol, byte[] icerik, int? degerSutunu = null)
    {
        var form = new MultipartFormDataContent();
        var dosya = new ByteArrayContent(icerik);
        dosya.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(dosya, "dosya", "liste.xlsx");
        if (degerSutunu is { } d)
        {
            form.Add(new StringContent(d.ToString()), "degerSutunu");
        }

        return Istemci(_token).PostAsync(yol, form);
    }

    private static byte[] Excel(string degerBasligi, params (string No, decimal? Deger)[] satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Liste");
        s.Cell(1, 1).Value = "OGRENCINO";
        s.Cell(1, 2).Value = "ADSOYAD";
        s.Cell(1, 3).Value = degerBasligi;
        for (var i = 0; i < satirlar.Length; i++)
        {
            s.Cell(i + 2, 1).Value = satirlar[i].No;
            s.Cell(i + 2, 2).Value = $"ÖĞRENCİ {satirlar[i].No[^1]}";
            if (satirlar[i].Deger is { } d)
            {
                s.Cell(i + 2, 3).Value = d;
            }
        }

        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    private async Task HazirlaAsync()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        _token = (await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token;
        _dersId = (await PostAsync<DersOzetiDto>("/api/dersler", new { kod = "BIL301", ad = "Veri Yapıları", yil = "2026-2027", donem = "Guz" })).Id;
    }

    /// <summary>Tek sorulu açık uçlu sınavı puanlı sınıf listesiyle girip tamamlar (puanlar 1. adımda listeden alınır).</summary>
    private async Task SinavGirAsync(string tur, params (string No, decimal? Puan)[] ogrenciler)
    {
        var sinav = $"/api/dersler/{_dersId}/sinavlar/{tur}";
        (await Istemci(_token).PostAsJsonAsync($"/api/dersler/{_dersId}/sinavlar", new { tur, format = "AcikUclu" })).StatusCode
            .Should().Be(HttpStatusCode.Created);
        await OkuAsync<DosyalarDto>(await YukleAsync($"{sinav}/dosyalar/sinif-listesi", Excel("SINAVNOTU", ogrenciler)));
        await PutAsync<SoruYapisiDto>($"{sinav}/acik-uclu/soru-yapisi", new { soruSayisi = 1, maksPuan = 100, dinamikPuan = true });
        await PostAsync<NotYuklemeDto>($"{sinav}/acik-uclu/puanlar/tamamla");
        await PostAsync<NotDuzenlemeDto>($"{sinav}/not-duzenleme/tamamla");
        await PutAsync<OgrenmeCiktilariDto>($"{sinav}/ogrenme-ciktilari", new
        {
            ciktilar = new[] { new { ogrenmeCiktisiId = (Guid?)null, aciklama = "Problemi modeller", sorular = new[] { 1 } } },
        });
        await PostAsync<OgrenmeCiktilariDto>($"{sinav}/ogrenme-ciktilari/tamamla");
    }

    private async Task OrnekDonemAsync()
    {
        await SinavGirAsync("Vize", ("240000001", 50), ("240000002", 40), ("240000003", 63), ("240000004", 90), ("240000005", null));
        await SinavGirAsync("Final", ("240000001", 70), ("240000002", 30), ("240000003", 52), ("240000004", null), ("240000005", null), ("240000006", 80));
        await SinavGirAsync("Butunleme", ("240000002", 75));
    }

    /// <summary>Yönetici, Yönetim Paneli › Notlandırma Yönetmeliği'nden kaydeder (alt sınırı değişen şema yeni sürüm alır).</summary>
    private async Task YonetmeligiDegistirAsync(NotlandirmaYonetmeligi y, decimal ciktiEsigi = 50)
    {
        if (!_adminVar)
        {
            await KullaniciEkleAsync("admin@selcuk.edu.tr", "AdminSifre1", Rol.Admin);
            _adminVar = true;
        }

        var admin = Istemci((await GirisAsync("admin@selcuk.edu.tr", "AdminSifre1")).Token);
        var yanit = await admin.PutAsJsonAsync("/api/yonetim/notlandirma", new
        {
            semaAdi = y.HarfSemasi.Ad,
            araliklar = y.HarfSemasi.Araliklar,
            y.VizeAgirligi,
            y.FinalAgirligi,
            y.GecmeEsigi,
            y.SartliHarfler,
            y.GanoEsigi,
            ciktiEsigi,
        }, JsonAyarlari.Api);
        await OkuAsync<NotlandirmaAyarlariDto>(yanit);
    }

    private bool _adminVar;

    [Fact]
    public async Task Gecme_esigi_yonetmelikten_okunur_ve_sinav_tamamlanirken_analize_kopyalanir()
    {
        await HazirlaAsync();
        await YonetmeligiDegistirAsync(NotlandirmaYonetmeligi.Varsayilan with { GecmeEsigi = 70 }, ciktiEsigi: 40);

        await SinavGirAsync("Vize", ("240000001", 65), ("240000002", 75));

        var a = await GetAsync<AcikUcluAnaliziDto>($"/api/dersler/{_dersId}/sinavlar/Vize/acik-uclu/analiz");
        a.Kurallar.GecmeEsigi.Should().Be(70);
        a.Kurallar.CiktiEsigi.Should().Be(40);
        a.BasariOrani.Should().Be(50, "65 < 70 ≤ 75");

        // Sonradan eşik değişse de tamamlanmış sınavın analizi değişmez.
        await YonetmeligiDegistirAsync(NotlandirmaYonetmeligi.Varsayilan);
        (await GetAsync<AcikUcluAnaliziDto>($"/api/dersler/{_dersId}/sinavlar/Vize/acik-uclu/analiz")).Kurallar.GecmeEsigi.Should().Be(70);
    }

    [Fact]
    public async Task Elle_hesaplanmis_ornekle_donem_raporu_birebir_ayni()
    {
        await HazirlaAsync();
        await SinavGirAsync("Vize", ("240000001", 50));

        var kapali = await Istemci(_token).GetAsync(Donem);
        kapali.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await kapali.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Be(DonemDegerlendirmeKurali.KapaliAciklamasi);

        await Istemci(_token).DeleteAsync($"/api/dersler/{_dersId}/sinavlar/Vize");
        await OrnekDonemAsync();
        (await GetAsync<DersDetayDto>($"/api/dersler/{_dersId}")).DonemDegerlendirmeAcik.Should().BeTrue();

        var r = await GetAsync<DonemDegerlendirmeDto>(Donem);

        r.Kurallar.Yonetmelik.VizeAgirligi.Should().Be(40);
        r.GuncelKurallarFarkli.Should().BeFalse();
        var o = r.Ogrenciler.ToDictionary(x => x.OgrenciNo);
        o["240000001"].Should().Match<DonemOgrencisiDto>(x => x.Agirlikli == 62 && x.Harf == "CC" && x.Durum == DonemDurumu.Gecti);
        o["240000002"].Should().Match<DonemOgrencisiDto>(
            x => x.Butunleme == 75 && x.Etkin == 75 && x.EtkinSinav == EtkinSinav.Butunleme && x.Agirlikli == 61 && x.Harf == "CC");
        o["240000003"].Should().Match<DonemOgrencisiDto>(x => x.Agirlikli == 56 && x.Harf == "DC" && x.Durum == DonemDurumu.Sartli);
        o["240000004"].Should().Match<DonemOgrencisiDto>(x => x.Final == null && x.Agirlikli == 36 && x.Durum == DonemDurumu.Kaldi && !x.SinavlaraGirmedi);
        o["240000005"].Should().Match<DonemOgrencisiDto>(x => x.SinavlaraGirmedi && x.Harf == "FF" && x.Durum == DonemDurumu.Kaldi);
        o["240000006"].Should().Match<DonemOgrencisiDto>(x => x.Vize == null && x.Agirlikli == 48 && x.EksikListeler.SequenceEqual(new[] { SinavTuru.Vize }));
        o["240000002"].EksikListeler.Should().BeEmpty("bütünleme listesinde olmamak normaldir");

        r.Ozet.Should().Match<DonemOzeti>(z => z.Toplam == 6 && z.Giren == 5 && z.Gecti == 2 && z.Sartli == 1 && z.Kaldi == 2 && z.SinavlaraGirmedi == 1);
        r.Ozet.BasariOrani.Should().Be(40);
        r.HarfDagilimi.Single(h => h.Harf == "CC").Sayi.Should().Be(2);
        r.HarfDagilimi.Single(h => h.Harf == "FF").Sayi.Should().Be(2, "hiçbir sınava girmeyen dağılıma katılmaz");
        r.Sinavlar.Select(s => s.Tur).Should().Equal(SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme);
        r.Uyarilar.Should().ContainSingle(u => u.StartsWith("1 öğrenci yalnızca bazı sınav listelerinde var"));
        r.Ciktilar.Should().HaveCount(3, "her sınavda yeni çıktı açıldı (farklı kimlik)");
        r.Ciktilar.Should().OnlyContain(c => c.Ortalama == null, "yalnız toplam puan var; soru bazlı puan yok");

        // GANO: tablodan (kabul ölçütü 9) ve Excel'den.
        r = await PutAsync<DonemDegerlendirmeDto>($"{Donem}/gano", new { degerler = new[] { new { ogrenciNo = "240000003", gano = 2.60m } } });
        r.Ogrenciler.Single(x => x.OgrenciNo == "240000003").Should().Match<DonemOgrencisiDto>(x => x.Durum == DonemDurumu.Gecti && x.GanoIleKarar);
        r.Ozet.Gecti.Should().Be(3);
        r.Ozet.Sartli.Should().Be(0);

        var yukleme = await OkuAsync<GanoYuklemeSonucuDto>(await YukleAsync($"{Donem}/gano/excel-yukle", Excel("GANO", ("240000003", 2.40m), ("249999999", 3), ("240000001", null))));
        yukleme.Yazilan.Should().Be(1);
        yukleme.ListedeOlmayanlar.Should().ContainSingle(x => x.OgrenciNo == "249999999");
        yukleme.BosDeger.Should().Be(1);
        yukleme.Rapor!.Ogrenciler.Single(x => x.OgrenciNo == "240000003").Durum.Should().Be(DonemDurumu.Kaldi);

        r = await PutAsync<DonemDegerlendirmeDto>($"{Donem}/gano", new { degerler = new[] { new { ogrenciNo = "240000003", gano = (decimal?)null } } });
        r.Ogrenciler.Single(x => x.OgrenciNo == "240000003").Durum.Should().Be(DonemDurumu.Sartli);

        var yok = await Istemci(_token).PutAsJsonAsync($"{Donem}/gano", new { degerler = new[] { new { ogrenciNo = "249999999", gano = 3m } } });
        yok.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var aralik = await Istemci(_token).PutAsJsonAsync($"{Donem}/gano", new { degerler = new[] { new { ogrenciNo = "240000001", gano = 4.5m } } });
        aralik.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Donem_exceli_dort_sayfa_elle_hesaplanan_ornekle_ayni()
    {
        await HazirlaAsync();
        await OrnekDonemAsync();
        (await Istemci(_token).PutAsJsonAsync($"/api/dersler/{_dersId}/sinavlar/Vize/tarih", new { sinavTarihi = "2026-11-14" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var yanit = await Istemci(_token).GetAsync($"{Donem}/excel");

        yanit.StatusCode.Should().Be(HttpStatusCode.OK);
        yanit.Content.Headers.ContentDisposition!.FileNameStar.Should().EndWith("_Donem_Degerlendirmesi.xlsx");
        using var kitap = new XLWorkbook(new MemoryStream(await yanit.Content.ReadAsByteArrayAsync()));
        kitap.Worksheets.Select(w => w.Name).Should().Equal("Kurs Özeti", "Öğrenci Puanları", "Sınav İstatistikleri", "Öğrenme Çıktıları");

        var ozet = kitap.Worksheet("Kurs Özeti");
        XLCellValue Deger(string ad) => ozet.CellsUsed().First(c => c.GetString() == ad).CellRight().Value;
        Deger("Toplam sınav sayısı").GetNumber().Should().Be(3);
        Deger("Kayıtlı öğrenci").GetNumber().Should().Be(6);
        Deger("Sınavlara giren").GetNumber().Should().Be(5);
        Deger("Başarı oranı (Geçti / Giren), %").GetNumber().Should().Be(40);

        // Sütunlar: No, Ad, Vize, Vize Harf, Final, Final Harf, Bütünleme, Bütünleme Harf, Etkin, Ağırlıklı, Harf, Durum, GANO, Not.
        var p = kitap.Worksheet("Öğrenci Puanları");
        p.Cell(1, 7).GetString().Should().Be("Bütünleme");
        var satirlar = p.RowsUsed().Skip(1).ToDictionary(r => r.Cell(1).GetString());
        var iki = satirlar["240000002"];
        new[] { 3, 5, 7, 10 }.Select(c => iki.Cell(c).GetDouble()).Should().Equal(40, 30, 75, 61);
        new[] { 4, 6, 8, 11, 12 }.Select(c => iki.Cell(c).GetString()).Should().Equal("FF", "FF", "CB", "CC", "Geçti");
        iki.Cell(9).GetString().Should().Be("75 (Büt)");
        satirlar["240000003"].Cell(12).GetString().Should().Be("Şartlı");
        satirlar["240000005"].Cell(14).GetString().Should().Be("Sınavlara girmedi");
        satirlar["240000006"].Cell(3).GetString().Should().Be("-");
        satirlar["240000006"].Cell(14).GetString().Should().Be("Vize listesinde yok");

        var ist = kitap.Worksheet("Sınav İstatistikleri");
        ist.Cell(5, 1).GetString().Should().Be("Dönem (ağırlıklı ortalama)");
        ist.Cell(1, 12).GetString().Should().Be("Sınav Tarihi");
        ist.Cell(2, 1).GetString().Should().Be("Vize");
        ist.Cell(2, 12).GetString().Should().Be("14.11.2026");
        ist.Cell(3, 12).GetString().Should().Be("-", "finalin tarihi girilmedi");
        Deger("Sınavlar").GetText().Should().Be("Vize (14.11.2026), Final, Bütünleme");
        ist.Cell(5, 6).GetDouble().Should().Be(Math.Round((62 + 61 + 56 + 36 + 48) / 5.0, 2));
        kitap.Worksheet("Öğrenme Çıktıları").Cell(2, 4).GetString().Should().Be("Hesaplanamadı");
        kitap.Worksheets.SelectMany(w => w.CellsUsed()).Should().NotContain(c => c.HasFormula);
    }

    [Fact]
    public async Task Kurallar_degisince_eski_rapor_degismez_yeniden_hesaplayinca_yeni_kural_kullanilir()
    {
        await HazirlaAsync();
        await OrnekDonemAsync();
        (await GetAsync<DonemDegerlendirmeDto>(Donem)).Ogrenciler[0].Agirlikli.Should().Be(62);

        // Kabul ölçütü 6: yönetici ağırlığı ve harf şemasını değiştirir.
        var yeniSema = HarfNotuSemasi.Varsayilan with
        {
            Araliklar = [new("AA", 90), new("BA", 85), new("BB", 80), new("CB", 70), new("CC", 65), new("DC", 50), new("FF", 0)],
        };
        await YonetmeligiDegistirAsync(NotlandirmaYonetmeligi.Varsayilan with { VizeAgirligi = 30, FinalAgirligi = 70, HarfSemasi = yeniSema });

        var eski = await GetAsync<DonemDegerlendirmeDto>(Donem);
        eski.Ogrenciler[0].Agirlikli.Should().Be(62, "dönem kaydındaki snapshot kullanılır");
        eski.Ogrenciler[0].Harf.Should().Be("CC");
        eski.GuncelKurallarFarkli.Should().BeTrue();

        // Tamamlanmış sınavın harf sütunu da sınavın kendi snapshot'ını kullanır (64 eski şemada CC, yenisinde DC olurdu).
        var vize = await GetAsync<NotDuzenlemeDto>($"/api/dersler/{_dersId}/sinavlar/Vize/not-duzenleme");
        vize.HarfSemasi.Surum.Should().Be(1);
        vize.Ogrenciler.Single(x => x.OgrenciNo == "240000003").Harf.Should().Be("CC", "63 eski şemada CC");

        var yeni = await PostAsync<DonemDegerlendirmeDto>($"{Donem}/yeniden-hesapla");
        yeni.GuncelKurallarFarkli.Should().BeFalse();
        yeni.Kurallar.Yonetmelik.VizeAgirligi.Should().Be(30);
        yeni.Kurallar.Yonetmelik.HarfSemasi.Surum.Should().Be(2, "alt sınırı değişen şema yeni sürüm alır");
        yeni.Ogrenciler[0].Agirlikli.Should().Be(64); // 15 + 49
        yeni.Ogrenciler[0].Harf.Should().Be("DC", "yeni şemada CC 65'ten başlar");
        yeni.Ogrenciler[0].Durum.Should().Be(DonemDurumu.Sartli);

        // Açık uçlu analizde harf notu ve dağılımı (Aşama 7'den devreden).
        var analiz = await GetAsync<AcikUcluAnaliziDto>($"/api/dersler/{_dersId}/sinavlar/Vize/acik-uclu/analiz");
        analiz.HarfSemasi.Surum.Should().Be(1);
        analiz.Ogrenciler.Single(x => x.OgrenciNo == "240000004").Harf.Should().Be("AA");
        analiz.HarfDagilimi.Sum(h => h.Sayi).Should().Be(4);
    }

    [Fact]
    public async Task Taslak_sinav_hesaba_katilmaz_ve_uyari_verilir_baskasinin_dersine_erisilemez()
    {
        await HazirlaAsync();
        await SinavGirAsync("Vize", ("240000001", 50));
        await SinavGirAsync("Final", ("240000001", 70));
        (await Istemci(_token).PostAsJsonAsync($"/api/dersler/{_dersId}/sinavlar", new { tur = "Butunleme", format = "AcikUclu" })).EnsureSuccessStatusCode();

        var r = await GetAsync<DonemDegerlendirmeDto>(Donem);

        r.Sinavlar.Should().HaveCount(2);
        r.Uyarilar.Should().Contain(u => u.StartsWith("Bütünleme sınavı tamamlanmadığı"));

        await KullaniciEkleAsync("baska@selcuk.edu.tr", "BaskaSifre1");
        var baska = (await GirisAsync("baska@selcuk.edu.tr", "BaskaSifre1")).Token;
        (await Istemci(baska).GetAsync(Donem)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"{Donem}/excel")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
