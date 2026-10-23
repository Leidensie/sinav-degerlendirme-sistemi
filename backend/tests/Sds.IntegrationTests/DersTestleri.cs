using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Dersler;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

public class DersTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private async Task<string> HocaTokeniAsync(string eposta = "hoca@selcuk.edu.tr", Rol rol = Rol.OgretimUyesi)
    {
        await KullaniciEkleAsync(eposta, "HocaSifre1", rol);
        return (await GirisAsync(eposta, "HocaSifre1")).Token;
    }

    private static object Istek(string kod = "bil301", string yil = "2026-2027", string donem = "Guz") =>
        new { kod, ad = "Veri Yapıları", yil, donem, ogretimTuru = "NormalVeIkinciOgretim", sinif = 3 };

    private async Task<DersOzetiDto> OlusturAsync(string token, object istek)
    {
        var yanit = await Istemci(token).PostAsJsonAsync("/api/dersler", istek);
        yanit.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await yanit.Content.ReadFromJsonAsync<DersOzetiDto>(JsonAyarlari.Api))!;
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        yanit.EnsureSuccessStatusCode();
        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    [Fact]
    public async Task Ogretim_uyesi_ders_acar_listeler_ve_detayini_gorur()
    {
        var token = await HocaTokeniAsync();

        var ders = await OlusturAsync(token, Istek());
        ders.Kod.Should().Be("BIL301");
        ders.OgretimTuru.Should().Be(OgretimTuru.NormalVeIkinciOgretim);

        var liste = await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2026-2027"));
        liste.Should().ContainSingle().Which.Id.Should().Be(ders.Id);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2025-2026"))).Should().BeEmpty();

        var detay = await OkuAsync<DersDetayDto>(await Istemci(token).GetAsync($"/api/dersler/{ders.Id}"));
        detay.Egitmenler.Should().ContainSingle().Which.AdSoyad.Should().Be("Test Kullanıcısı");
        detay.Sinavlar.Should().HaveCount(3);
        detay.DonemDegerlendirmeAcik.Should().BeFalse();
    }

    [Fact]
    public async Task Baska_ogretim_uyesi_dersin_detayina_erisemez_ve_listesinde_gormez()
    {
        var sahip = await HocaTokeniAsync();
        var ders = await OlusturAsync(sahip, Istek());
        var baska = await HocaTokeniAsync("baska@selcuk.edu.tr", Rol.OgretimUyesi | Rol.Admin);

        (await Istemci(baska).GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"/api/dersler/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(baska).GetAsync("/api/dersler?yil=2026-2027"))).Should().BeEmpty();
    }

    [Fact]
    public async Task Yalniz_admin_ders_uclarina_erisemez_girissiz_istek_401_alir()
    {
        var admin = await HocaTokeniAsync("admin@selcuk.edu.tr", Rol.Admin);

        (await Istemci(admin).PostAsJsonAsync("/api/dersler", Istek())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(admin).GetAsync("/api/dersler?yil=2026-2027")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(admin).GetAsync("/api/akademik-yillar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci().GetAsync("/api/dersler?yil=2026-2027")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ayni_donemde_ayni_kod_400_ve_turkce_mesaj_doner()
    {
        var token = await HocaTokeniAsync();
        await OlusturAsync(token, Istek("BİL301"));

        var yanit = await Istemci(token).PostAsJsonAsync("/api/dersler", Istek("bil301"));

        yanit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("2026-2027 Güz döneminde BIL301");
        await OlusturAsync(token, Istek("BİL301", donem: "Bahar"));
    }

    [Fact]
    public async Task Gecersiz_istekler_400_doner()
    {
        var token = await HocaTokeniAsync();

        (await Istemci(token).PostAsJsonAsync("/api/dersler", Istek(yil: "2026"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(token).PostAsJsonAsync("/api/dersler", Istek(kod: ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(token).PostAsJsonAsync("/api/dersler", Istek(donem: "Yaz"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(token).GetAsync("/api/dersler")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Yil_secicisi_guncel_yili_ve_eski_ders_yillarini_doner()
    {
        var token = await HocaTokeniAsync();
        await OlusturAsync(token, Istek(yil: "2010-2011"));

        var yillar = await OkuAsync<AkademikYillarDto>(await Istemci(token).GetAsync("/api/akademik-yillar"));

        yillar.Yillar.Should().Contain(yillar.GuncelYil).And.Contain("2010-2011");
        yillar.Yillar.Should().BeInDescendingOrder();
        var eskiDersler = await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2010-2011"));
        eskiDersler.Should().ContainSingle();
    }

    [Fact]
    public async Task Turkce_ve_ASCII_yazilan_kod_ayni_ders_sayilir_yalniz_rakamli_kod_gecerlidir()
    {
        var token = await HocaTokeniAsync();
        await OlusturAsync(token, Istek("BİL301"));

        (await Istemci(token).PostAsJsonAsync("/api/dersler", Istek("BIL301"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await OlusturAsync(token, Istek("3301258"))).Kod.Should().Be("3301258");
    }

    [Fact]
    public async Task Egitmen_dersi_gunceller_kod_ve_donem_degismez()
    {
        var token = await HocaTokeniAsync();
        var ders = await OlusturAsync(token, Istek());

        var yanit = await Istemci(token).PutAsJsonAsync(
            $"/api/dersler/{ders.Id}", new { ad = "Algoritmalar", ogretimTuru = (string?)null, sinif = 4, kod = "MAT999" });
        var guncel = await OkuAsync<DersOzetiDto>(yanit);

        guncel.Ad.Should().Be("Algoritmalar");
        guncel.OgretimTuru.Should().BeNull();
        guncel.Sinif.Should().Be(4);
        guncel.Kod.Should().Be("BIL301");
        var detay = await OkuAsync<DersDetayDto>(await Istemci(token).GetAsync($"/api/dersler/{ders.Id}"));
        detay.Ad.Should().Be("Algoritmalar");
        detay.Silinebilir.Should().BeTrue();

        (await Istemci(token).PutAsJsonAsync($"/api/dersler/{ders.Id}", new { ad = "" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Egitmen_sinavi_olmayan_dersi_siler()
    {
        var token = await HocaTokeniAsync();
        var ders = await OlusturAsync(token, Istek());

        (await Istemci(token).DeleteAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await Istemci(token).GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2026-2027"))).Should().BeEmpty();
        await OlusturAsync(token, Istek());
    }

    [Fact]
    public async Task Baska_ogretim_uyesi_dersi_guncelleyemez_ve_silemez()
    {
        var sahip = await HocaTokeniAsync();
        var ders = await OlusturAsync(sahip, Istek());
        var baska = await HocaTokeniAsync("baska@selcuk.edu.tr");

        (await Istemci(baska).PutAsJsonAsync($"/api/dersler/{ders.Id}", new { ad = "Ele geçirildi" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).DeleteAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await OkuAsync<DersDetayDto>(await Istemci(sahip).GetAsync($"/api/dersler/{ders.Id}"))).Ad.Should().Be("Veri Yapıları");
    }
}
