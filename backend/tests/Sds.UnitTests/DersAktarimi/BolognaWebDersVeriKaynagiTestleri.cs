using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Sds.Application.DersAktarimi;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Infrastructure.Bologna;

namespace Sds.UnitTests.DersAktarimi;

/// <summary>
/// Bologna sitesinden ders verisi okuma. Gerçek site çağrılmaz: <c>TestVerisi/Bologna</c>'daki sayfalar sitenin Aralık 2026 biçiminde kaydedilmiş,
/// ders listesi 5 derse indirilmiş ve hoca adları sahte adlarla değiştirilmiştir.
/// </summary>
public class BolognaWebDersVeriKaynagiTestleri
{
    private const string Program = "teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans";
    private const string Temel = "https://bologna.ornek.test";

    private static string Sayfa(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestVerisi", "Bologna", ad));

    /// <summary>Kaydedilmiş sayfaları adresine göre veren sahte site; aynı anda kaç istek geldiğini ölçer.</summary>
    private sealed class SahteSite : HttpMessageHandler
    {
        private int suren;

        public int EnFazlaEsZamanli { get; private set; }

        public List<string> Istekler { get; } = [];

        public HashSet<string> BozukAyrintilar { get; } = [];

        public TimeSpan Gecikme { get; init; } = TimeSpan.FromMilliseconds(30);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var adres = request.RequestUri!.PathAndQuery;
            lock (Istekler)
            {
                Istekler.Add(adres);
                EnFazlaEsZamanli = Math.Max(EnFazlaEsZamanli, ++suren);
            }

            try
            {
                await Task.Delay(Gecikme, cancellationToken);
                string? govde = adres switch
                {
                    "/tr/partialBirimListele/?id=lisans" => Sayfa("program-listesi.html"),
                    $"/tr/Dersler/{Program}" => Sayfa("ders-listesi.html"),
                    _ when adres.StartsWith("/Home/IDersAyrinti?id=", StringComparison.Ordinal) => Ayrinti(adres),
                    _ => null,
                };
                return govde is null
                    ? new HttpResponseMessage(HttpStatusCode.InternalServerError)
                    : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(govde, Encoding.UTF8, "text/html") };
            }
            finally
            {
                lock (Istekler)
                {
                    suren--;
                }
            }
        }

        private string? Ayrinti(string adres)
        {
            var id = adres["/Home/IDersAyrinti?id=".Length..].Split('&')[0];
            return BozukAyrintilar.Contains(id) ? null : Sayfa($"ayrinti-{id}.html");
        }
    }

    private sealed class KopukSite : HttpMessageHandler
    {
        public int Istek { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Istek++;
            throw new HttpRequestException("bağlantı yok");
        }
    }

    private sealed class Ilerlemeler : IProgress<KaynakIlerlemesi>
    {
        public List<KaynakIlerlemesi> Liste { get; } = [];

        public void Report(KaynakIlerlemesi value)
        {
            lock (Liste)
            {
                Liste.Add(value);
            }
        }
    }

    private static BolognaWebDersVeriKaynagi Kaynak(HttpMessageHandler site, Action<BolognaAyarlari>? ayarla = null)
    {
        var ayar = new BolognaAyarlari { TemelAdres = Temel + "/", YenidenDenemeBekleme = TimeSpan.Zero };
        ayarla?.Invoke(ayar);
        return new BolognaWebDersVeriKaynagi(new HttpClient(site), ayar, NullLogger<BolognaWebDersVeriKaynagi>.Instance);
    }

    private static DersKaynagiIstegi Istek(bool secmeli = false) =>
        new(BolumId: Guid.NewGuid(), BolumAdi: "Bilgisayar Mühendisliği", FakulteAdi: "Teknoloji Fakültesi", SecmeliDersler: secmeli);

    [Fact]
    public async Task Program_bolum_adindan_bulunur_zorunlu_dersler_ciktilari_ve_hocalariyla_okunur()
    {
        var site = new SahteSite();
        var ilerleme = new Ilerlemeler();

        var veri = await Kaynak(site).OkuAsync(Istek(), ilerleme);

        veri.Hatalar.Should().BeEmpty();
        veri.Dersler.Select(d => (d.Kod, d.Ad, d.Yariyil, d.Donem, d.Akts)).Should().Equal(
            ("3301151", "MATEMATİK-1", 1, Donem.Guz, 6m),
            ("3301152", "FİZİK-1", 1, Donem.Guz, 6m),
            ("3301251", "MATEMATİK-2", 2, Donem.Bahar, 6m));
        veri.Dersler.Should().OnlyContain(d => d.Kredi == null && d.OgretimTuru == null, "sitede ulusal kredi ve öğretim türü yok");
        veri.Ciktilar.GroupBy(c => c.DersKodu).ToDictionary(g => g.Key, g => g.Count())
            .Should().Equal(new Dictionary<string, int> { ["3301151"] = 6, ["3301152"] = 5, ["3301251"] = 6 });
        veri.Ciktilar.First().Should().Be(new KaynakCikti(1, "3301151", 1, "Temel sayı kümelerini ve çeşitlerini, denklem ve eşitsizlikleri tanımlayabilme"));
        veri.Hocalar.Should().BeEquivalentTo(new[]
        {
            new KaynakHoca("3301151", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani),
            new KaynakHoca("3301152", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani),
            new KaynakHoca("3301251", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani),
        });
        veri.Personel.Should().BeEmpty("sitede e-posta yok; hesaplar eşleştirmeden gelir");
        veri.Etiket.Should().Be("bologna.ornek.test");
        veri.Uyarilar.Should().ContainSingle(u => u.Contains("2 seçmeli ders alınmadı"));
        ilerleme.Liste.First().Should().Be(new KaynakIlerlemesi(0, 3));
        ilerleme.Liste.Should().Contain(new KaynakIlerlemesi(3, 3));
        site.Istekler.Should().Contain("/tr/partialBirimListele/?id=lisans").And.Contain($"/tr/Dersler/{Program}");
        site.Istekler.Should().Contain($"/Home/IDersAyrinti?id=38467&lang=tr&programId={Program}");
    }

    [Fact]
    public async Task Secmeli_dersler_istenirse_gelir_ogretim_elemani_yoksa_koordinator_atanir()
    {
        var veri = await Kaynak(new SahteSite()).OkuAsync(Istek(secmeli: true));

        veri.Hatalar.Should().BeEmpty();
        veri.Dersler.Select(d => d.Kod).Should().Equal("3301151", "3301152", "3301251", "3301461", "3301462");
        veri.Dersler.Single(d => d.Kod == "3301461").Should().Match<KaynakDers>(d => d.Yariyil == 4 && d.Donem == Donem.Bahar && d.Sinif == 2 && d.Akts == 2);
        veri.Hocalar!.Where(h => h.DersKodu.StartsWith("33014", StringComparison.Ordinal)).Select(h => h.AdSoyad)
            .Should().Equal("ARŞ.GÖR.DR. KEMAL ŞAHİN", "ARŞ.GÖR.DR. KEMAL ŞAHİN");
        veri.Uyarilar.Should().BeEmpty();
    }

    [Fact]
    public async Task Siteye_ayni_anda_en_fazla_uc_istek_gider()
    {
        var site = new SahteSite { Gecikme = TimeSpan.FromMilliseconds(80) };

        await Kaynak(site).OkuAsync(Istek(secmeli: true));

        site.Istekler.Count(i => i.StartsWith("/Home/IDersAyrinti", StringComparison.Ordinal)).Should().Be(5);
        site.EnFazlaEsZamanli.Should().BeInRange(2, 3);
    }

    [Fact]
    public async Task Site_erisilemezse_bir_kez_yeniden_denenir_turkce_hata_excel_onerir()
    {
        var site = new KopukSite();

        var oku = () => Kaynak(site).OkuAsync(Istek());

        (await oku.Should().ThrowAsync<IsKuraliHatasi>()).Which.Message.Should()
            .Contain("Bologna sitesine (https://bologna.ornek.test) ulaşılamadı").And.Contain("Excel şablonuyla");
        site.Istek.Should().Be(2);
    }

    [Fact]
    public async Task Ayrintisi_alinamayan_ders_hata_olarak_bildirilir_digerleri_okunur()
    {
        var site = new SahteSite();
        site.BozukAyrintilar.Add("32009");

        var veri = await Kaynak(site).OkuAsync(Istek());

        veri.Hatalar.Should().ContainSingle().Which.Mesaj.Should().StartWith("3301152 FİZİK-1: ayrıntı sayfası alınamadı");
        veri.Dersler.Should().HaveCount(3);
        veri.Ciktilar.Should().NotContain(c => c.DersKodu == "3301152");
        site.Istekler.Count(i => i.Contains("id=32009", StringComparison.Ordinal)).Should().Be(2, "bir kez yeniden denenir");
    }

    [Fact]
    public async Task Program_kodu_ayarda_varsa_birim_listesi_okunmaz()
    {
        var istek = Istek();
        var site = new SahteSite();

        var veri = await Kaynak(site, a => a.Programlar[istek.BolumId!.Value.ToString()] = Program).OkuAsync(istek);

        veri.Dersler.Should().HaveCount(3);
        site.Istekler.Should().NotContain(i => i.Contains("partialBirimListele", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Bolum_sitede_bulunamazsa_ayar_ve_excel_onerilir()
    {
        var oku = () => Kaynak(new SahteSite()).OkuAsync(Istek() with { BolumAdi = "Uzay Mühendisliği" });

        (await oku.Should().ThrowAsync<IsKuraliHatasi>()).Which.Message.Should()
            .Contain("\"Teknoloji Fakültesi / Uzay Mühendisliği\" lisans programı bulunamadı").And.Contain("Bologna__Programlar__").And.Contain("Excel");
    }
}

/// <summary>Bologna sayfalarının ayrıştırılması (kaydedilmiş sayfalar).</summary>
public class BolognaSayfalariTestleri
{
    private static string Sayfa(string ad) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "TestVerisi", "Bologna", ad));

    [Fact]
    public void Birim_listesinden_programlar_fakulte_ve_bolumleriyle_okunur()
    {
        var programlar = BolognaSayfalari.Programlar(Sayfa("program-listesi.html"));

        programlar.Should().HaveCountGreaterThan(50);
        programlar.Should().ContainSingle(p => p.Kod == "teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans")
            .Which.Should().Be(new BolognaProgrami("Teknoloji Fakültesi", "Bilgisayar Mühendisliği", "Bilgisayar Mühendisliği", "teknoloji-bilgisayar_muhendisligi-bilgisayar_muhendisligi-lisans"));
    }

    [Fact]
    public void Ders_listesi_yariyil_tur_ve_ayrinti_kimligiyle_okunur()
    {
        var dersler = BolognaSayfalari.Dersler(Sayfa("ders-listesi.html"));

        dersler.Should().HaveCount(5);
        dersler[0].Should().Be(new BolognaDersSatiri(1, "3301151", "MATEMATİK-1", 6, false, "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", "38467"));
        dersler.Where(d => d.Secmeli).Select(d => (d.Kod, d.Yariyil)).Should().Equal(("3301461", 4), ("3301462", 4));
    }

    [Fact]
    public void Ders_ayrintisindan_saatler_hocalar_ve_ogrenme_ciktilari_okunur()
    {
        var a = BolognaSayfalari.Ayrinti(Sayfa("ayrinti-32009.html"));

        a.Should().Match<BolognaDersAyrintisi>(x => x.Kod == "3301152" && x.Yariyil == 1 && x.Teorik == 3 && x.Uygulama == 1 && x.Akts == 6);
        a.Hocalar.Should().Equal(("Koordinatör", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK"), ("Öğretim Elemanı", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK"));
        a.Ciktilar.Select(c => c.Sira).Should().Equal(1, 2, 3, 4, 5);
        a.Ciktilar[0].Metin.Should().StartWith("Fizik alanındaki güncel bilgilere");
    }

    [Fact]
    public void Secmeli_dersin_ayrintisinda_yalniz_koordinator_vardir()
    {
        var a = BolognaSayfalari.Ayrinti(Sayfa("ayrinti-38208.html"));

        a.Hocalar.Should().Equal(("Koordinatör", "ARŞ.GÖR.DR. KEMAL ŞAHİN"));
        a.Ciktilar.Should().HaveCount(6);
    }
}
