using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Optik;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>Yönetim paneli (GEREKSINIMLER §11, kabul ölçütü 2): kullanıcı işlemleri, eğitmen ataması, yönetmelik ve optik form ayarları.</summary>
public class YonetimTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private HttpClient _admin = null!;
    private Guid _adminId;

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        if (!yanit.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{(int)yanit.StatusCode}: {await yanit.Content.ReadAsStringAsync()}");
        }

        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private static async Task<string> HataAsync(HttpResponseMessage yanit)
    {
        yanit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        return (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail!;
    }

    private async Task AdminAsync()
    {
        _adminId = (await KullaniciEkleAsync("admin@selcuk.edu.tr", "AdminSifre1", Rol.Dekanlik)).Id;
        _admin = Istemci((await GirisAsync("admin@selcuk.edu.tr", "AdminSifre1")).Token);
    }

    [Fact]
    public async Task Notlandirma_yonetmeligi_kaydedilir_hatali_deger_reddedilir_semalar_listelenir()
    {
        await AdminAsync();
        var ilk = await OkuAsync<NotlandirmaAyarlariDto>(await _admin.GetAsync("/api/yonetim/notlandirma"));
        ilk.Yonetmelik.VizeAgirligi.Should().Be(40);
        ilk.Semalar.Should().ContainSingle(s => s.Ad == "Varsayılan");
        ilk.CiktiEsigi.Should().Be(50);

        object Istek(string sema, object[] araliklar, decimal vize = 40, decimal final = 60, string[]? sartli = null) => new
        {
            semaAdi = sema,
            araliklar,
            vizeAgirligi = vize,
            finalAgirligi = final,
            gecmeEsigi = 55,
            sartliHarfler = sartli ?? ["DC"],
            ganoEsigi = 2.5m,
            ciktiEsigi = 60,
        };

        object[] dortlu = [new { harf = "A", altSinir = 85 }, new { harf = "B", altSinir = 70 }, new { harf = "C", altSinir = 55 }, new { harf = "F", altSinir = 0 }];
        (await HataAsync(await _admin.PutAsJsonAsync("/api/yonetim/notlandirma", Istek("Dörtlü", dortlu))))
            .Should().Contain("Şartlı harf DC harf şemasında yok");
        (await HataAsync(await _admin.PutAsJsonAsync("/api/yonetim/notlandirma", Istek("Dörtlü", dortlu, vize: 50, sartli: ["C"]))))
            .Should().Contain("%100");

        var kayit = await OkuAsync<NotlandirmaAyarlariDto>(await _admin.PutAsJsonAsync("/api/yonetim/notlandirma", Istek("Dörtlü", dortlu, sartli: ["c"])));

        kayit.Yonetmelik.HarfSemasi.Ad.Should().Be("Dörtlü");
        kayit.Yonetmelik.SartliHarfler.Should().Equal("C");
        kayit.Yonetmelik.GecmeEsigi.Should().Be(55);
        kayit.CiktiEsigi.Should().Be(60);
        kayit.Semalar.Select(s => s.Ad).Should().Equal("Varsayılan", "Dörtlü");
        kayit.GuncellemeTarihi.Should().NotBeNull();

        (await HataAsync(await _admin.DeleteAsync("/api/yonetim/notlandirma/semalar/Dörtlü"))).Should().Contain("kullanılan şema");
        var geri = await OkuAsync<NotlandirmaAyarlariDto>(
            await _admin.PutAsJsonAsync("/api/yonetim/notlandirma", Istek("Varsayılan", [.. ilk.Yonetmelik.HarfSemasi.Araliklar.Select(a => (object)a)])));
        geri.Yonetmelik.HarfSemasi.Surum.Should().Be(1, "alt sınırları değişmeyen şema aynı sürümde kalır");
        (await OkuAsync<NotlandirmaAyarlariDto>(await _admin.DeleteAsync("/api/yonetim/notlandirma/semalar/Dörtlü"))).Semalar.Should().ContainSingle();
    }

    [Fact]
    public async Task Optik_form_ayari_kaydedilir_cakisan_alan_ve_tekrar_eden_kod_reddedilir()
    {
        await AdminAsync();
        var ilk = await OkuAsync<OptikFormAyarlariDto>(await _admin.GetAsync("/api/yonetim/optik-form"));
        ilk.Format.Should().Be(OptikFormatAyari.Varsayilan);
        ilk.SinavTuruKodlari[SinavTuru.Final].Should().Be("2");
        ilk.OrnekSatirlar.Should().HaveCount(4);

        var kodlar = new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "1", [SinavTuru.Final] = "2", [SinavTuru.Butunleme] = "3" };
        var cakisan = OptikFormatAyari.Varsayilan with { Kitapcik = new AlanAraligi(8, 8) };
        (await HataAsync(await _admin.PutAsJsonAsync("/api/yonetim/optik-form", new { format = cakisan, sinavTuruKodlari = kodlar }, JsonAyarlari.Api)))
            .Should().Contain("çakışıyor");
        var tekrar = new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "1", [SinavTuru.Final] = "1", [SinavTuru.Butunleme] = "3" };
        (await HataAsync(await _admin.PutAsJsonAsync("/api/yonetim/optik-form", new { format = OptikFormatAyari.Varsayilan, sinavTuruKodlari = tekrar }, JsonAyarlari.Api)))
            .Should().Contain("birden fazla");

        var yeni = OptikFormatAyari.Varsayilan with { AdSoyad = new AlanAraligi(21, 40), CevapBitis = 141 };
        var kodlar2 = new Dictionary<SinavTuru, string> { [SinavTuru.Vize] = "V", [SinavTuru.Final] = "F", [SinavTuru.Butunleme] = "B" };
        var kayit = await OkuAsync<OptikFormAyarlariDto>(
            await _admin.PutAsJsonAsync("/api/yonetim/optik-form", new { format = yeni, sinavTuruKodlari = kodlar2 }, JsonAyarlari.Api));

        kayit.Format.Should().Be(yeni);
        kayit.SinavTuruKodlari[SinavTuru.Butunleme].Should().Be("B");
        (await OkuAsync<OptikFormAyarlariDto>(await _admin.GetAsync("/api/yonetim/optik-form"))).Format.AdSoyad.Bitis.Should().Be(40);
    }

    [Fact]
    public async Task Yapay_zeka_durumu_yapilandirilmadi_doner_giris_ister()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "HocaSifre1");
        var hoca = Istemci((await GirisAsync("hoca@selcuk.edu.tr", "HocaSifre1")).Token);

        var durum = await OkuAsync<Sds.Application.YapayZeka.YapayZekaDurumu>(await hoca.GetAsync("/api/yapay-zeka/durum"));

        durum.Should().Be(new Sds.Application.YapayZeka.YapayZekaDurumu(false, "Yapay zeka servisi henüz yapılandırılmadı."));
        (await Istemci().GetAsync("/api/yapay-zeka/durum")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
