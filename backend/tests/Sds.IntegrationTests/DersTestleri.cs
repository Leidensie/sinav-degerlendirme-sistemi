using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Dersler;
using Sds.Application.Kurum;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>Ders açma, düzenleme, silme (bölüm başkanı) ve ders panosu / ders sayfası (öğretim elemanı) (GEREKSINIMLER §6, v2 §1).</summary>
public class DersTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly string Bolum = $"/api/bolumler/{VarsayilanKurum.BolumId}";

    private HttpClient _baskan = null!;
    private HttpClient _dekan = null!;
    private Guid _hocaId;

    private async Task<string> TokenAsync(string eposta, Rol rol = Rol.OgretimElemani)
    {
        await KullaniciEkleAsync(eposta, "HocaSifre1", rol);
        return (await GirisAsync(eposta, "HocaSifre1")).Token;
    }

    /// <summary>Dekanlık, bölüm başkanı ve bir öğretim elemanı; 2026-2027 Güz ve Bahar açık.</summary>
    private async Task<string> HazirlaAsync()
    {
        _dekan = Istemci(await TokenAsync("dekan@selcuk.edu.tr", Rol.Dekanlik));
        _baskan = Istemci(await TokenAsync("baskan@selcuk.edu.tr", Rol.BolumBaskani));
        var hoca = await TokenAsync("hoca@selcuk.edu.tr");
        _hocaId = await KullaniciIdAsync("hoca@selcuk.edu.tr");
        await DonemAcAsync("2026-2027", "Guz");
        await DonemAcAsync("2026-2027", "Bahar");
        return hoca;
    }

    private async Task DonemAcAsync(string yil, string donem) =>
        (await _dekan.PostAsJsonAsync("/api/yonetim/donemler", new { yil, donem })).EnsureSuccessStatusCode();

    private object Istek(string kod = "bil301", string yil = "2026-2027", string donem = "Guz", Guid? egitmen = null) =>
        new { kod, ad = "Veri Yapıları", yil, donem, ogretimTuru = "NormalVeIkinciOgretim", sinif = 3, egitmenId = egitmen ?? _hocaId };

    private async Task<DersOzetiDto> OlusturAsync(object istek)
    {
        var yanit = await _baskan.PostAsJsonAsync($"{Bolum}/dersler", istek);
        yanit.StatusCode.Should().Be(HttpStatusCode.Created, await yanit.Content.ReadAsStringAsync());
        return (await yanit.Content.ReadFromJsonAsync<DersOzetiDto>(JsonAyarlari.Api))!;
    }

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        yanit.IsSuccessStatusCode.Should().BeTrue(await yanit.Content.ReadAsStringAsync());
        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    [Fact]
    public async Task Bolum_baskani_ders_acar_ogretim_elemani_listeler_ve_detayini_gorur()
    {
        var token = await HazirlaAsync();

        var ders = await OlusturAsync(Istek());
        ders.Kod.Should().Be("BIL301");
        ders.OgretimTuru.Should().Be(OgretimTuru.NormalVeIkinciOgretim);

        var liste = await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2026-2027"));
        liste.Should().ContainSingle().Which.Should().Match<DersOzetiDto>(d => d.Id == ders.Id && d.Rol == DersteRol.Egitmen);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2025-2026"))).Should().BeEmpty();

        var detay = await OkuAsync<DersDetayDto>(await Istemci(token).GetAsync($"/api/dersler/{ders.Id}"));
        detay.Egitmenler.Should().ContainSingle().Which.AdSoyad.Should().Be("Test Kullanıcısı");
        detay.Sinavlar.Should().HaveCount(3);
        detay.DonemDegerlendirmeAcik.Should().BeFalse();
        detay.Rolum.Should().Be(DersteRol.Egitmen);
        detay.BolumAdi.Should().Be(VarsayilanKurum.BolumAdi);

        var bolumDersleri = await OkuAsync<BolumDersleriDto>(await _baskan.GetAsync($"{Bolum}/dersler?yil=2026-2027"));
        bolumDersleri.Dersler.Should().ContainSingle().Which.Egitmenler.Should().ContainSingle(e => e.Id == _hocaId);
        bolumDersleri.AcikDonemler.Should().HaveCount(2);
    }

    [Fact]
    public async Task Baska_ogretim_elemani_dersin_detayina_erisemez_ve_listesinde_gormez()
    {
        await HazirlaAsync();
        var ders = await OlusturAsync(Istek());
        var baska = await TokenAsync("baska@selcuk.edu.tr", Rol.OgretimElemani | Rol.Dekanlik);

        (await Istemci(baska).GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(baska).GetAsync($"/api/dersler/{Guid.NewGuid()}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(baska).GetAsync("/api/dersler?yil=2026-2027"))).Should().BeEmpty();
    }

    [Fact]
    public async Task Dekanlik_ve_ogretim_elemani_ders_acamaz_girissiz_istek_401_alir()
    {
        var hoca = await HazirlaAsync();

        (await _dekan.GetAsync("/api/dersler?yil=2026-2027")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _dekan.GetAsync("/api/akademik-yillar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _dekan.PostAsJsonAsync($"{Bolum}/dersler", Istek())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(hoca).PostAsJsonAsync($"{Bolum}/dersler", Istek())).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Istemci(hoca).PostAsJsonAsync("/api/dersler", Istek())).StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
        (await Istemci().GetAsync("/api/dersler?yil=2026-2027")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Ayni_donemde_ayni_kod_400_ve_turkce_mesaj_doner_acilmamis_doneme_ders_eklenemez()
    {
        await HazirlaAsync();
        await OlusturAsync(Istek("BİL301"));

        var yanit = await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek("bil301"));

        yanit.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().StartWith("2026-2027 Güz döneminde BIL301");
        await OlusturAsync(Istek("BİL301", donem: "Bahar"));

        var acilmamis = await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek(yil: "2010-2011"));
        (await acilmamis.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("henüz açılmamış");
    }

    [Fact]
    public async Task Gecersiz_istekler_400_doner()
    {
        var token = await HazirlaAsync();

        (await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek(yil: "2026"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek(kod: ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek(donem: "Yaz"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(token).GetAsync("/api/dersler")).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Yil_secicisi_guncel_yili_ve_eski_ders_yillarini_doner()
    {
        var token = await HazirlaAsync();
        await DersAcAsync(_hocaId, yil: "2010-2011");

        var yillar = await OkuAsync<AkademikYillarDto>(await Istemci(token).GetAsync("/api/akademik-yillar"));

        yillar.Yillar.Should().Contain(yillar.GuncelYil).And.Contain("2010-2011");
        yillar.Yillar.Should().BeInDescendingOrder();
        var eskiDersler = await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2010-2011"));
        eskiDersler.Should().ContainSingle();
    }

    [Fact]
    public async Task Turkce_ve_ASCII_yazilan_kod_ayni_ders_sayilir_yalniz_rakamli_kod_gecerlidir()
    {
        await HazirlaAsync();
        await OlusturAsync(Istek("BİL301"));

        (await _baskan.PostAsJsonAsync($"{Bolum}/dersler", Istek("BIL301"))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await OlusturAsync(Istek("3301258"))).Kod.Should().Be("3301258");
    }

    [Fact]
    public async Task Bolum_baskani_dersi_gunceller_kod_ve_donem_degismez()
    {
        var token = await HazirlaAsync();
        var ders = await OlusturAsync(Istek());

        var yanit = await _baskan.PutAsJsonAsync(
            $"{Bolum}/dersler/{ders.Id}", new { ad = "Algoritmalar", ogretimTuru = (string?)null, sinif = 4, kod = "MAT999" });
        var guncel = await OkuAsync<DersOzetiDto>(yanit);

        guncel.Ad.Should().Be("Algoritmalar");
        guncel.OgretimTuru.Should().BeNull();
        guncel.Sinif.Should().Be(4);
        guncel.Kod.Should().Be("BIL301");
        var detay = await OkuAsync<DersDetayDto>(await Istemci(token).GetAsync($"/api/dersler/{ders.Id}"));
        detay.Ad.Should().Be("Algoritmalar");
        detay.Silinebilir.Should().BeTrue();

        (await _baskan.PutAsJsonAsync($"{Bolum}/dersler/{ders.Id}", new { ad = "" })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Istemci(token).PutAsJsonAsync($"/api/dersler/{ders.Id}", new { ad = "Hoca" })).StatusCode.Should().Be(HttpStatusCode.MethodNotAllowed);
    }

    [Fact]
    public async Task Bolum_baskani_sinavi_olmayan_dersi_siler()
    {
        var token = await HazirlaAsync();
        var ders = await OlusturAsync(Istek());

        (await _baskan.DeleteAsync($"{Bolum}/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await Istemci(token).GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await OkuAsync<List<DersOzetiDto>>(await Istemci(token).GetAsync("/api/dersler?yil=2026-2027"))).Should().BeEmpty();
        await OlusturAsync(Istek());
    }

    [Fact]
    public async Task Bolum_baskani_egitmen_atar_cikarir_son_egitmen_cikarilamaz()
    {
        await HazirlaAsync();
        var ders = await OlusturAsync(Istek());
        var ikinci = Istemci(await TokenAsync("ikinci@selcuk.edu.tr"));
        var ikinciId = await KullaniciIdAsync("ikinci@selcuk.edu.tr");
        (await ikinci.GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var atandi = await OkuAsync<BolumDersiDto>(await _baskan.PostAsJsonAsync($"{Bolum}/dersler/{ders.Id}/egitmenler", new { kullaniciId = ikinciId }));
        atandi.Egitmenler.Should().HaveCount(2);
        (await ikinci.GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.OK, "atanan eğitmen derse erişir");

        var baskanId = await KullaniciIdAsync("baskan@selcuk.edu.tr");
        (await _baskan.PostAsJsonAsync($"{Bolum}/dersler/{ders.Id}/egitmenler", new { kullaniciId = baskanId }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest, "öğretim elemanı rolü olmayan eğitmen olamaz");

        var cikti = await OkuAsync<BolumDersiDto>(await _baskan.DeleteAsync($"{Bolum}/dersler/{ders.Id}/egitmenler/{ikinciId}"));
        cikti.Egitmenler.Should().ContainSingle();
        (await ikinci.GetAsync($"/api/dersler/{ders.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var son = await _baskan.DeleteAsync($"{Bolum}/dersler/{ders.Id}/egitmenler/{_hocaId}");
        (await son.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail.Should().Contain("en az bir eğitmeni");
    }
}
