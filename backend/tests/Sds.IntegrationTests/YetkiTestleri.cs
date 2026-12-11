using System.Net;
using System.Net.Http.Json;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.IntegrationTests.Altyapi;

namespace Sds.IntegrationTests;

/// <summary>
/// Yetki sunucuda denetlenir (GEREKSINIMLER-v2 §1): her rol, yetkisi dışındaki uçları API'yi doğrudan çağırdığında 403 alır
/// (menüde görünmemesi yetmez). Başka bölüm, başka ders ve yardımcının yetkisi dışındaki işler ayrı ayrı denenir.
/// </summary>
public class YetkiTestleri(ApiFabrikasi fabrika) : ApiTestiTemeli(fabrika)
{
    private const string Sifre = "Sifre12345";

    private Guid _bolumA;
    private Guid _bolumB;
    private Guid _dersA;
    private Guid _dersB;
    private Guid _hocaA;
    private Guid _hocaB;
    private Guid _yardimciA;
    private Guid _talepB;

    /// <summary>
    /// İki bölüm: A (başlangıç bölümü) ve B. Her bölümde başkan, öğretim elemanı ve yardımcı; her bölümde bir ders. Yardımcı A, ders A'ya atanmış.
    /// B bölümündeki öğretim elemanının bekleyen bir şifre talebi var.
    /// </summary>
    private async Task HazirlaAsync()
    {
        _bolumA = VarsayilanKurum.BolumId;
        await KullaniciEkleAsync("dekan@selcuk.edu.tr", Sifre, Rol.Dekanlik);
        _bolumB = await BolumEkleAsync("Elektrik-Elektronik Mühendisliği");
        await KullaniciEkleAsync("baskanA@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: _bolumA);
        await KullaniciEkleAsync("baskanB@selcuk.edu.tr", Sifre, Rol.BolumBaskani, bolumId: _bolumB);
        _hocaA = (await KullaniciEkleAsync("hocaA@selcuk.edu.tr", Sifre, bolumId: _bolumA)).Id;
        _hocaB = (await KullaniciEkleAsync("hocaB@selcuk.edu.tr", Sifre, bolumId: _bolumB)).Id;
        _yardimciA = (await KullaniciEkleAsync("yardimciA@selcuk.edu.tr", Sifre, Rol.Yardimci, bolumId: _bolumA)).Id;
        await KullaniciEkleAsync("yardimciB@selcuk.edu.tr", Sifre, Rol.Yardimci, bolumId: _bolumB);
        _dersA = await DersAcAsync(_hocaA, "BIL301", bolumId: _bolumA);
        _dersB = await DersAcAsync(_hocaB, "EEM201", "Devre Analizi", bolumId: _bolumB);
        (await Istemci(await TokenAsync("hocaA@selcuk.edu.tr")).PostAsJsonAsync($"/api/dersler/{_dersA}/yardimcilar", new { kullaniciId = _yardimciA }))
            .EnsureSuccessStatusCode();
        (await Istemci(await TokenAsync("hocaA@selcuk.edu.tr")).PostAsJsonAsync($"/api/dersler/{_dersA}/sinavlar", new { tur = "Vize", format = "CoktanSecmeli" }))
            .EnsureSuccessStatusCode();
        (await Istemci().PostAsJsonAsync("/api/auth/sifremi-unuttum", new { eposta = "hocaB@selcuk.edu.tr" })).EnsureSuccessStatusCode();
        var talepler = await Istemci(await TokenAsync("baskanB@selcuk.edu.tr"))
            .GetFromJsonAsync<List<Sds.Application.Auth.SifreTalebiDto>>($"/api/bolumler/{_bolumB}/sifre-talepleri?durum=Bekleyen", JsonAyarlari.Api);
        _talepB = talepler!.Single().Id;
    }

    private async Task<string> TokenAsync(string eposta) => (await GirisAsync(eposta, Sifre)).Token;

    private async Task<HttpClient> IstemciAsync(string eposta) => Istemci(await TokenAsync(eposta));

    private static async Task Yasak(HttpClient istemci, HttpMethod metot, string adres, object? govde = null)
    {
        using var istek = new HttpRequestMessage(metot, adres) { Content = govde is null ? null : JsonContent.Create(govde) };
        var yanit = await istemci.SendAsync(istek);
        yanit.StatusCode.Should().Be(HttpStatusCode.Forbidden, $"{metot} {adres}");
    }

    private string DersB => $"/api/dersler/{_dersB}";

    private string DersA => $"/api/dersler/{_dersA}";

    /// <summary>Dekanlığa ait uçlar (örnekler).</summary>
    private IEnumerable<(HttpMethod, string, object?)> DekanlikUclari() =>
    [
        (HttpMethod.Get, "/api/yonetim/bolumler", null),
        (HttpMethod.Post, "/api/yonetim/bolumler", new { ad = "Yeni Bölüm" }),
        (HttpMethod.Post, $"/api/yonetim/bolumler/{_bolumA}/baskan", new { kullaniciId = _hocaA }),
        (HttpMethod.Get, "/api/yonetim/donemler", null),
        (HttpMethod.Post, "/api/yonetim/donemler", new { yil = "2030-2031", donem = "Guz" }),
        (HttpMethod.Get, "/api/yonetim/notlandirma", null),
        (HttpMethod.Put, "/api/yonetim/optik-form", new { }),
        (HttpMethod.Get, "/api/yonetim/sifre-talepleri?durum=Bekleyen", null),
        (HttpMethod.Post, $"/api/yonetim/kullanicilar/{_hocaA}/sifre-sifirla", null),
        (HttpMethod.Put, "/api/yonetim/fakulte", new { ad = "Ele geçirildi" }),
    ];

    /// <summary>Verilen bölümün başkanına ait uçlar (örnekler).</summary>
    private static IEnumerable<(HttpMethod, string, object?)> BolumUclari(Guid bolum, Guid ders, Guid kullanici) =>
    [
        (HttpMethod.Get, $"/api/bolumler/{bolum}", null),
        (HttpMethod.Get, $"/api/bolumler/{bolum}/kullanicilar", null),
        (HttpMethod.Post, $"/api/bolumler/{bolum}/kullanicilar", new { adSoyad = "X", eposta = "x@selcuk.edu.tr", personelNo = "1", ogretimElemani = true }),
        (HttpMethod.Post, $"/api/bolumler/{bolum}/kullanicilar/{kullanici}/sifre-sifirla", null),
        (HttpMethod.Post, $"/api/bolumler/{bolum}/kullanicilar/{kullanici}/pasiflestir", null),
        (HttpMethod.Get, $"/api/bolumler/{bolum}/dersler", null),
        (HttpMethod.Post, $"/api/bolumler/{bolum}/dersler", new { kod = "X101", ad = "X", yil = "2026-2027", donem = "Guz" }),
        (HttpMethod.Put, $"/api/bolumler/{bolum}/dersler/{ders}", new { ad = "Ele geçirildi" }),
        (HttpMethod.Delete, $"/api/bolumler/{bolum}/dersler/{ders}", null),
        (HttpMethod.Post, $"/api/bolumler/{bolum}/dersler/{ders}/egitmenler", new { kullaniciId = kullanici }),
        (HttpMethod.Get, $"/api/bolumler/{bolum}/sifre-talepleri?durum=Bekleyen", null),
    ];

    /// <summary>Bir dersin sınav uçları (örnekler: okuma, yazma, rapor).</summary>
    private static IEnumerable<(HttpMethod, string, object?)> DersUclari(string ders) =>
    [
        (HttpMethod.Get, ders, null),
        (HttpMethod.Post, $"{ders}/sinavlar", new { tur = "Final", format = "CoktanSecmeli" }),
        (HttpMethod.Get, $"{ders}/sinavlar/Vize", null),
        (HttpMethod.Put, $"{ders}/sinavlar/Vize/tarih", new { sinavTarihi = "2026-11-16" }),
        (HttpMethod.Delete, $"{ders}/sinavlar/Vize", null),
        (HttpMethod.Get, $"{ders}/sinavlar/Vize/analiz", null),
        (HttpMethod.Get, $"{ders}/donem-degerlendirme", null),
        (HttpMethod.Get, $"{ders}/ogrenme-ciktilari", null),
    ];

    private async Task HepsiYasakAsync(HttpClient istemci, IEnumerable<(HttpMethod Metot, string Adres, object? Govde)> uclar)
    {
        foreach (var (metot, adres, govde) in uclar)
        {
            await Yasak(istemci, metot, adres, govde);
        }
    }

    [Fact]
    public async Task Ogretim_elemani_baska_dersin_dekanligin_ve_bolum_baskaninin_uclarina_403_alir()
    {
        await HazirlaAsync();
        var hoca = await IstemciAsync("hocaA@selcuk.edu.tr");

        await HepsiYasakAsync(hoca, DersUclari(DersB));
        await HepsiYasakAsync(hoca, DekanlikUclari());
        await HepsiYasakAsync(hoca, BolumUclari(_bolumA, _dersA, _yardimciA));
    }

    [Fact]
    public async Task Yardimci_atanmadigi_derse_yardimci_atamaya_bolum_ve_dekanlik_islerine_403_alir()
    {
        await HazirlaAsync();
        var yardimci = await IstemciAsync("yardimciA@selcuk.edu.tr");
        var hocaB = await IstemciAsync("hocaB@selcuk.edu.tr");
        _ = hocaB;

        (await yardimci.GetAsync(DersA)).StatusCode.Should().Be(HttpStatusCode.OK, "atandığı derse erişir");
        await HepsiYasakAsync(yardimci, DersUclari(DersB));
        await Yasak(yardimci, HttpMethod.Get, $"{DersA}/yardimci-adaylari");
        await Yasak(yardimci, HttpMethod.Post, $"{DersA}/yardimcilar", new { kullaniciId = _yardimciA });
        await Yasak(yardimci, HttpMethod.Delete, $"{DersA}/yardimcilar/{_yardimciA}");
        await HepsiYasakAsync(yardimci, DekanlikUclari());
        await HepsiYasakAsync(yardimci, BolumUclari(_bolumA, _dersA, _hocaA));
    }

    [Fact]
    public async Task Bolum_baskani_baska_bolumun_ve_dekanligin_uclarina_ve_derslerin_sinavlarina_403_alir()
    {
        await HazirlaAsync();
        var baskanA = await IstemciAsync("baskanA@selcuk.edu.tr");

        await HepsiYasakAsync(baskanA, BolumUclari(_bolumB, _dersB, _hocaB));
        await HepsiYasakAsync(baskanA, DekanlikUclari());
        await HepsiYasakAsync(baskanA, DersUclari(DersA));

        // Kendi bölüm rotasıyla başka bölümün kaydına uzanmak da 403.
        await Yasak(baskanA, HttpMethod.Put, $"/api/bolumler/{_bolumA}/dersler/{_dersB}", new { ad = "Ele geçirildi" });
        await Yasak(baskanA, HttpMethod.Delete, $"/api/bolumler/{_bolumA}/dersler/{_dersB}");
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/dersler/{_dersB}/egitmenler", new { kullaniciId = _hocaA });
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/dersler/{_dersA}/egitmenler", new { kullaniciId = _hocaB });
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/kullanicilar/{_hocaB}/sifre-sifirla");
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/kullanicilar/{_hocaB}/pasiflestir");
        await Yasak(baskanA, HttpMethod.Put, $"/api/bolumler/{_bolumA}/kullanicilar/{_hocaB}/roller", new { ogretimElemani = false, yardimci = true });
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/sifre-talepleri/{_talepB}/onayla");
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/sifre-talepleri/{_talepB}/reddet");
        var baskanBId = await KullaniciIdAsync("baskanB@selcuk.edu.tr");
        await Yasak(baskanA, HttpMethod.Post, $"/api/bolumler/{_bolumA}/kullanicilar/{baskanBId}/sifre-sifirla");

        (await (await IstemciAsync("hocaB@selcuk.edu.tr")).GetAsync(DersB)).StatusCode.Should().Be(HttpStatusCode.OK, "B bölümünün dersi değişmedi");
    }

    [Fact]
    public async Task Dekanlik_ders_ve_bolum_baskani_uclarina_403_alir()
    {
        await HazirlaAsync();
        var dekan = await IstemciAsync("dekan@selcuk.edu.tr");

        await HepsiYasakAsync(dekan, DersUclari(DersA));
        await HepsiYasakAsync(dekan, BolumUclari(_bolumA, _dersA, _hocaA));
        await Yasak(dekan, HttpMethod.Get, "/api/dersler?yil=2026-2027");
        await Yasak(dekan, HttpMethod.Post, $"{DersA}/yardimcilar", new { kullaniciId = _yardimciA });
        await Yasak(dekan, HttpMethod.Post, $"/api/yonetim/sifre-talepleri/{_talepB}/onayla");
    }

    [Fact]
    public async Task Bolum_baskani_ayni_zamanda_ogretim_elemaniysa_yalniz_kendi_dersine_erisir()
    {
        await HazirlaAsync();
        var cift = (await KullaniciEkleAsync("cift@selcuk.edu.tr", Sifre, Rol.BolumBaskani | Rol.OgretimElemani, bolumId: _bolumB)).Id;
        var kendiDersi = await DersAcAsync(cift, "EEM301", bolumId: _bolumB);
        var istemci = await IstemciAsync("cift@selcuk.edu.tr");

        (await istemci.GetAsync($"/api/dersler/{kendiDersi}")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await istemci.GetAsync($"/api/bolumler/{_bolumB}/kullanicilar")).StatusCode.Should().Be(HttpStatusCode.OK);
        await HepsiYasakAsync(istemci, DersUclari(DersB));
        await HepsiYasakAsync(istemci, BolumUclari(_bolumA, _dersA, _hocaA));
    }
}
