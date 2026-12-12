using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Sds.Application.Auth;
using Sds.Application.Dersler;
using Sds.Application.Kurum;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>Dekanlık ve bölüm başkanı akışları (GEREKSINIMLER-v2 §1, §2): bölüm, başkan, dönem, hesaplar, rastgele şifreler, yardımcı.</summary>
public class KurumTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private static readonly string Bolum = $"/api/bolumler/{VarsayilanKurum.BolumId}";

    private static async Task<T> OkuAsync<T>(HttpResponseMessage yanit)
    {
        yanit.IsSuccessStatusCode.Should().BeTrue(await yanit.Content.ReadAsStringAsync());
        return (await yanit.Content.ReadFromJsonAsync<T>(JsonAyarlari.Api))!;
    }

    private static async Task<string> HataAsync(HttpResponseMessage yanit, HttpStatusCode beklenen = HttpStatusCode.BadRequest)
    {
        yanit.StatusCode.Should().Be(beklenen);
        return (await yanit.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail!;
    }

    private async Task<HttpClient> GirAsync(string eposta, Rol rol, Guid? bolumId = null)
    {
        await KullaniciEkleAsync(eposta, "Sifre12345", rol, bolumId: bolumId);
        return Istemci((await GirisAsync(eposta, "Sifre12345")).Token);
    }

    [Fact]
    public async Task Dekanlik_bolum_acar_yeni_hesapla_baskan_atar_baskan_gecici_sifreyle_girer()
    {
        var dekan = await GirAsync("dekan@selcuk.edu.tr", Rol.Dekanlik);

        (await OkuAsync<FakulteDto>(await dekan.GetAsync("/api/yonetim/fakulte"))).Ad.Should().Be(VarsayilanKurum.FakulteAdi);
        var bolum = await OkuAsync<BolumDto>(await dekan.PostAsJsonAsync("/api/yonetim/bolumler", new { ad = "  Elektrik-Elektronik   Mühendisliği " }));
        bolum.Ad.Should().Be("Elektrik-Elektronik Mühendisliği");
        (await HataAsync(await dekan.PostAsJsonAsync("/api/yonetim/bolumler", new { ad = "elektrik-elektronik mühendisliği" }))).Should().Contain("zaten var");

        var atandi = await OkuAsync<BaskanAtandiDto>(await dekan.PostAsJsonAsync($"/api/yonetim/bolumler/{bolum.Id}/baskan", new
        {
            adSoyad = "Prof. Dr. Ayşe Kaya", eposta = "ayse.kaya@selcuk.edu.tr", personelNo = "30001", unvan = "Prof. Dr.", ogretimElemani = true,
        }));
        atandi.Bolum.Baskan!.Eposta.Should().Be("ayse.kaya@selcuk.edu.tr");
        GeciciSifreKurali.GecerliMi(atandi.GeciciSifre!).Should().BeTrue();
        atandi.GeciciSifre.Should().NotContain("30001").And.NotContain("ayse");

        var giris = await GirisAsync("ayse.kaya@selcuk.edu.tr", atandi.GeciciSifre!);
        giris.Kullanici.MustChangePassword.Should().BeTrue();
        giris.Kullanici.Roller.Should().BeEquivalentTo(["OgretimElemani", "BolumBaskani"]);
        giris.Kullanici.BolumId.Should().Be(bolum.Id);
        (await Istemci(giris.Token).GetAsync($"/api/bolumler/{bolum.Id}/kullanicilar")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "önce şifre değişmeli");

        var bolumler = await OkuAsync<List<BolumDto>>(await dekan.GetAsync("/api/yonetim/bolumler"));
        bolumler.Select(b => b.Ad).Should().Equal("Bilgisayar Mühendisliği", "Elektrik-Elektronik Mühendisliği");
    }

    [Fact]
    public async Task Yeni_baskan_ataninca_eskinin_baskanligi_kalkar_ve_oturumu_duser()
    {
        var dekan = await GirAsync("dekan@selcuk.edu.tr", Rol.Dekanlik);
        await KullaniciEkleAsync("eski@selcuk.edu.tr", "Sifre12345", Rol.BolumBaskani);
        var eskiToken = (await GirisAsync("eski@selcuk.edu.tr", "Sifre12345")).Token;
        await KullaniciEkleAsync("yeni@selcuk.edu.tr", "Sifre12345");
        var yeniId = await KullaniciIdAsync("yeni@selcuk.edu.tr");

        var atandi = await OkuAsync<BaskanAtandiDto>(
            await dekan.PostAsJsonAsync($"/api/yonetim/bolumler/{VarsayilanKurum.BolumId}/baskan", new { kullaniciId = yeniId }));

        atandi.GeciciSifre.Should().BeNull();
        atandi.Bolum.Baskan!.Id.Should().Be(yeniId);
        (await Istemci(eskiToken).GetAsync($"{Bolum}/kullanicilar")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var eski = await GirisAsync("eski@selcuk.edu.tr", "Sifre12345");
        eski.Kullanici.Roller.Should().Equal("OgretimElemani");
        (await Istemci(eski.Token).GetAsync($"{Bolum}/kullanicilar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var yeni = await GirisAsync("yeni@selcuk.edu.tr", "Sifre12345");
        (await Istemci(yeni.Token).GetAsync($"{Bolum}/kullanicilar")).StatusCode.Should().Be(HttpStatusCode.OK);

        var dekanId = await KullaniciIdAsync("dekan@selcuk.edu.tr");
        (await HataAsync(await dekan.PostAsJsonAsync($"/api/yonetim/bolumler/{VarsayilanKurum.BolumId}/baskan", new { kullaniciId = dekanId })))
            .Should().Contain("Dekanlık");
    }

    [Fact]
    public async Task Bolum_baskani_hesap_acar_gecici_sifre_bir_kez_doner_roller_ve_sifirlama()
    {
        var baskan = await GirAsync("baskan@selcuk.edu.tr", Rol.BolumBaskani);

        var eklenen = await OkuAsync<BolumKullaniciEklendiDto>(await baskan.PostAsJsonAsync($"{Bolum}/kullanicilar", new
        {
            adSoyad = "Arş. Gör. Can Er", eposta = "Can.Er@Selcuk.edu.tr", personelNo = "40001", unvan = "Arş. Gör.", ogretimElemani = false, yardimci = true,
        }));
        eklenen.Kullanici.Should().Match<BolumKullanicisiDto>(k => k.Yardimci && !k.OgretimElemani && k.MustChangePassword && k.Eposta == "can.er@selcuk.edu.tr");
        GeciciSifreKurali.GecerliMi(eklenen.GeciciSifre).Should().BeTrue();
        (await GirisAsync("can.er@selcuk.edu.tr", eklenen.GeciciSifre)).Kullanici.BolumAdi.Should().Be(VarsayilanKurum.BolumAdi);

        var liste = await OkuAsync<List<BolumKullanicisiDto>>(await baskan.GetAsync($"{Bolum}/kullanicilar"));
        liste.Select(k => k.Eposta).Should().BeEquivalentTo(["baskan@selcuk.edu.tr", "can.er@selcuk.edu.tr"]);
        (await baskan.GetStringAsync($"{Bolum}/kullanicilar")).Should().NotContain(eklenen.GeciciSifre, "geçici şifre yalnız bir kez gösterilir");

        var rol = await OkuAsync<BolumKullanicisiDto>(
            await baskan.PutAsJsonAsync($"{Bolum}/kullanicilar/{eklenen.Kullanici.Id}/roller", new { ogretimElemani = true, yardimci = true }));
        rol.OgretimElemani.Should().BeTrue();
        (await HataAsync(await baskan.PutAsJsonAsync($"{Bolum}/kullanicilar/{eklenen.Kullanici.Id}/roller", new { ogretimElemani = false, yardimci = false })))
            .Should().Contain("en az bir rolü");

        var sifirlandi = await OkuAsync<GeciciSifreDto>(await baskan.PostAsync($"{Bolum}/kullanicilar/{eklenen.Kullanici.Id}/sifre-sifirla", null));
        sifirlandi.GeciciSifre.Should().NotBe(eklenen.GeciciSifre);
        (await GirisIstegiAsync("can.er@selcuk.edu.tr", eklenen.GeciciSifre)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await GirisAsync("can.er@selcuk.edu.tr", sifirlandi.GeciciSifre)).Kullanici.MustChangePassword.Should().BeTrue();

        var baskanId = await KullaniciIdAsync("baskan@selcuk.edu.tr");
        (await HataAsync(await baskan.PostAsync($"{Bolum}/kullanicilar/{baskanId}/sifre-sifirla", null))).Should().Contain("Şifre Değiştir");
        (await HataAsync(await baskan.PostAsync($"{Bolum}/kullanicilar/{baskanId}/pasiflestir", null))).Should().Contain("Kendi hesabınızı");

        var pasif = await OkuAsync<BolumKullanicisiDto>(await baskan.PostAsync($"{Bolum}/kullanicilar/{eklenen.Kullanici.Id}/pasiflestir", null));
        pasif.Aktif.Should().BeFalse();
        (await GirisIstegiAsync("can.er@selcuk.edu.tr", sifirlandi.GeciciSifre)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Dekanlik_yalniz_bolum_baskaninin_sifresini_sifirlar()
    {
        var dekan = await GirAsync("dekan@selcuk.edu.tr", Rol.Dekanlik);
        await KullaniciEkleAsync("baskan@selcuk.edu.tr", "Sifre12345", Rol.BolumBaskani);
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "Sifre12345");

        var sonuc = await OkuAsync<GeciciSifreDto>(
            await dekan.PostAsync($"/api/yonetim/kullanicilar/{await KullaniciIdAsync("baskan@selcuk.edu.tr")}/sifre-sifirla", null));
        (await GirisAsync("baskan@selcuk.edu.tr", sonuc.GeciciSifre)).Kullanici.MustChangePassword.Should().BeTrue();

        (await dekan.PostAsync($"/api/yonetim/kullanicilar/{await KullaniciIdAsync("hoca@selcuk.edu.tr")}/sifre-sifirla", null))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Donem_acilir_kapanir_arsivlenir_arsivde_ders_salt_okunur()
    {
        var dekan = await GirAsync("dekan@selcuk.edu.tr", Rol.Dekanlik);
        var hoca = await GirAsync("hoca@selcuk.edu.tr", Rol.OgretimElemani);
        var baskan = await GirAsync("baskan@selcuk.edu.tr", Rol.BolumBaskani);

        var donem = await OkuAsync<AkademikDonemDto>(await dekan.PostAsJsonAsync("/api/yonetim/donemler", new { yil = "2026-2027", donem = "Guz" }));
        donem.Durum.Should().Be(AkademikDonemDurumu.Acik);
        (await HataAsync(await dekan.PostAsJsonAsync("/api/yonetim/donemler", new { yil = "2026-2027", donem = "Guz" }))).Should().Contain("zaten var");
        var ders = await OkuAsync<DersOzetiDto>(await baskan.PostAsJsonAsync($"{Bolum}/dersler", new
        {
            kod = "BIL301", ad = "Veri Yapıları", yil = "2026-2027", donem = "Guz", egitmenId = await KullaniciIdAsync("hoca@selcuk.edu.tr"),
        }));
        (await hoca.PostAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" })).StatusCode.Should().Be(HttpStatusCode.Created);

        (await HataAsync(await dekan.PutAsJsonAsync($"/api/yonetim/donemler/{donem.Id}/durum", new { durum = "Arsiv" }))).Should().Contain("önce kapatılmalıdır");
        (await OkuAsync<AkademikDonemDto>(await dekan.PutAsJsonAsync($"/api/yonetim/donemler/{donem.Id}/durum", new { durum = "Kapali" }))).Durum
            .Should().Be(AkademikDonemDurumu.Kapali);
        (await HataAsync(await baskan.PostAsJsonAsync($"{Bolum}/dersler", new { kod = "BIL302", ad = "Algoritmalar", yil = "2026-2027", donem = "Guz" })))
            .Should().Contain("kapatılmış");
        (await hoca.PutAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar/Vize/tarih", new { sinavTarihi = "2026-11-16" })).StatusCode
            .Should().Be(HttpStatusCode.OK, "kapalı dönemde mevcut sınavda çalışma sürer");

        var arsiv = await OkuAsync<AkademikDonemDto>(await dekan.PutAsJsonAsync($"/api/yonetim/donemler/{donem.Id}/durum", new { durum = "Arsiv" }));
        arsiv.Durum.Should().Be(AkademikDonemDurumu.Arsiv);
        arsiv.DersSayisi.Should().Be(1);

        (await HataAsync(await hoca.PutAsJsonAsync($"/api/dersler/{ders.Id}/sinavlar/Vize/tarih", new { sinavTarihi = "2026-11-17" }), HttpStatusCode.Conflict))
            .Should().Contain("arşivlenmiş");
        (await hoca.DeleteAsync($"/api/dersler/{ders.Id}/sinavlar/Vize")).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await hoca.GetAsync($"/api/dersler/{ders.Id}/sinavlar/Vize")).StatusCode.Should().Be(HttpStatusCode.OK, "okuma açık kalır");
        (await OkuAsync<DersDetayDto>(await hoca.GetAsync($"/api/dersler/{ders.Id}"))).DonemDurumu.Should().Be(AkademikDonemDurumu.Arsiv);
        (await HataAsync(await baskan.PutAsJsonAsync($"{Bolum}/dersler/{ders.Id}", new { ad = "Yeni" }), HttpStatusCode.Conflict)).Should().Contain("arşivlenmiş");
        (await HataAsync(await dekan.PutAsJsonAsync($"/api/yonetim/donemler/{donem.Id}/durum", new { durum = "Acik" }))).Should().Contain("yeniden açılamaz");
    }

    [Fact]
    public async Task Egitmen_yardimci_atar_yardimci_derste_calisir_ama_yardimci_atayamaz()
    {
        await KullaniciEkleAsync("hoca@selcuk.edu.tr", "Sifre12345");
        var hoca = Istemci((await GirisAsync("hoca@selcuk.edu.tr", "Sifre12345")).Token);
        var yardimci = await GirAsync("yardimci@selcuk.edu.tr", Rol.Yardimci);
        var yardimciId = await KullaniciIdAsync("yardimci@selcuk.edu.tr");
        await KullaniciEkleAsync("yardimci2@selcuk.edu.tr", "Sifre12345", Rol.Yardimci);
        var dersId = await DersAcAsync(await KullaniciIdAsync("hoca@selcuk.edu.tr"));

        (await yardimci.GetAsync($"/api/dersler/{dersId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "atanmadan erişemez");
        (await OkuAsync<List<YardimciAdayiDto>>(await hoca.GetAsync($"/api/dersler/{dersId}/yardimci-adaylari"))).Should().HaveCount(2);

        var yardimcilar = await OkuAsync<List<EgitmenDto>>(await hoca.PostAsJsonAsync($"/api/dersler/{dersId}/yardimcilar", new { kullaniciId = yardimciId }));
        yardimcilar.Should().ContainSingle(y => y.Id == yardimciId);

        var pano = await OkuAsync<List<DersOzetiDto>>(await yardimci.GetAsync("/api/dersler?yil=2026-2027"));
        pano.Should().ContainSingle().Which.Rol.Should().Be(DersteRol.Yardimci);
        (await OkuAsync<DersDetayDto>(await yardimci.GetAsync($"/api/dersler/{dersId}"))).Rolum.Should().Be(DersteRol.Yardimci);
        (await yardimci.PostAsJsonAsync($"/api/dersler/{dersId}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" }))
            .StatusCode.Should().Be(HttpStatusCode.Created, "yardımcı sınav girer");
        (await yardimci.PutAsJsonAsync($"/api/dersler/{dersId}/sinavlar/Vize/tarih", new { sinavTarihi = "2026-11-16" })).StatusCode.Should().Be(HttpStatusCode.OK);

        var y2 = await KullaniciIdAsync("yardimci2@selcuk.edu.tr");
        (await yardimci.PostAsJsonAsync($"/api/dersler/{dersId}/yardimcilar", new { kullaniciId = y2 })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await yardimci.DeleteAsync($"/api/dersler/{dersId}/yardimcilar/{yardimciId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await yardimci.GetAsync($"/api/dersler/{dersId}/yardimci-adaylari")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await OkuAsync<List<EgitmenDto>>(await hoca.DeleteAsync($"/api/dersler/{dersId}/yardimcilar/{yardimciId}"))).Should().BeEmpty();
        (await yardimci.GetAsync($"/api/dersler/{dersId}")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "kaldırılınca erişim biter");
    }
}
