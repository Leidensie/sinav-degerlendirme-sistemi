using ClosedXML.Excel;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Sds.Application.DersAktarimi;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Infrastructure.DersAktarimi;
using Sds.Infrastructure.Dosyalar;

namespace Sds.UnitTests.DersAktarimi;

/// <summary>Bologna'daki hoca adlarının bölüm kullanıcılarıyla eşleştirilmesi; eşleşmeyene hesap açılmaz, e-postası Excel ile tamamlanır.</summary>
public class HocaEslestiriciTestleri
{
    private static readonly Guid Bolum = Guid.NewGuid();

    private static MevcutKisi Kisi(string ad, string eposta, Guid? bolum = null, Rol roller = Rol.OgretimElemani, string? unvan = "Dr. Öğr. Üyesi") =>
        new(Guid.NewGuid(), ad, eposta, "P" + Math.Abs(eposta.GetHashCode()) % 10000, unvan, roller, bolum ?? Bolum, true);

    private static DersVerisi Veri(params KaynakHoca[] hocalar) => new(
        [new KaynakDers(1, "3301151", "MATEMATİK-1", 1, Donem.Guz, null, null, 6), new KaynakDers(2, "3301152", "FİZİK-1", 1, Donem.Guz, null, null, 6)],
        [new KaynakCikti(1, "3301151", 1, "Limit bulabilme")],
        [], [], [], hocalar);

    [Theory]
    [InlineData("DR. ÖĞRETİM ÜYESİ AYŞE  YILDIZ", "Dr. Öğr. Üyesi", "Ayşe Yıldız")]
    [InlineData("DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", "Doç. Dr.", "Zeynep Kaya Öztürk")]
    [InlineData("PROF.DR. İLKAY ÇINAR", "Prof. Dr.", "İlkay Çınar")]
    [InlineData("ARŞ.GÖR.DR. KEMAL ŞAHİN", "Arş. Gör. Dr.", "Kemal Şahin")]
    [InlineData("ÖĞR.GÖR. BAHAR KUNDAK", "Öğr. Gör.", "Bahar Kundak")]
    [InlineData("Ayşe Yıldız", null, "Ayşe Yıldız")]
    public void Unvan_ayrilir_ad_turkce_kurallarla_duzgun_yazilir(string metin, string? unvan, string ad)
    {
        HocaAdi.Ayristir(metin).Should().Be((unvan, ad));
    }

    [Fact]
    public void Anahtar_unvan_buyuk_kucuk_harf_ve_turkce_karakterden_bagimsizdir()
    {
        HocaAdi.Anahtar("DOÇ.DR. ZEYNEP  KAYA ÖZTÜRK").Should().Be("ZEYNEP KAYA OZTURK")
            .And.Be(HocaAdi.Anahtar("Zeynep Kaya Ozturk")).And.Be(HocaAdi.Anahtar("Doç. Dr. zeynep kaya öztürk"));
    }

    [Fact]
    public void Bolumdeki_tek_kullaniciyla_eslesen_hoca_bilgileri_degismeden_atanir_eslesmeyen_eposta_gerekli_olur()
    {
        var ayse = Kisi("Ayşe Yıldız", "ayse@selcuk.edu.tr");
        var kisiler = new[] { ayse, Kisi("Zeynep Kaya Öztürk", "zeynep@baska.edu.tr", bolum: Guid.NewGuid()) };

        var e = HocaEslestirici.Eslestir(
            Veri(new KaynakHoca("3301151", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani),
                new("3301152", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani),
                new("3301151", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani)),
            Bolum, kisiler);

        e.EslesenHoca.Should().Be(1);
        e.Veri.Personel.Should().Equal(new KaynakPersonel(0, "Ayşe Yıldız", "ayse@selcuk.edu.tr", ayse.PersonelNo, "Dr. Öğr. Üyesi", true, false));
        e.Veri.Atamalar.Should().Equal(new KaynakAtama(0, "3301151", "ayse@selcuk.edu.tr", AtamaRolu.OgretimElemani, "Ayşe Yıldız"));
        e.EpostaGerekenler.Should().ContainSingle().Which.Should().BeEquivalentTo(
            new EpostaGerekenHoca("Zeynep Kaya Öztürk", "Doç. Dr.", HocaEslestirici.BolumdeYok, ["3301152", "3301151"]), o => o.WithStrictOrdering());
    }

    [Fact]
    public void Eslesen_hoca_karsilastirmada_ayni_cikar_eslesmeyene_hesap_acilmaz()
    {
        var ayse = Kisi("Ayşe Yıldız", "ayse@selcuk.edu.tr");
        var e = HocaEslestirici.Eslestir(
            Veri(new KaynakHoca("3301151", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani), new KaynakHoca("3301152", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani)),
            Bolum, [ayse]);
        var durum = new MevcutDurum(Bolum, "2026-2027", [], [], [ayse], new Dictionary<Donem, AkademikDonemDurumu> { [Donem.Guz] = AkademikDonemDurumu.Acik });

        var k = AktarimKarsilastirici.Karsilastir(e.Veri, durum);

        k.Hatalar.Should().BeEmpty();
        k.Personel.Should().ContainSingle().Which.Durum.Should().Be(DegisiklikDurumu.Ayni);
        k.Atamalar.Should().ContainSingle().Which.Should().Match<AtamaSatiri>(a => a.DersKodu == "3301151" && a.Durum == DegisiklikDurumu.Yeni);
    }

    [Fact]
    public void Ayni_adla_iki_kullanici_varsa_eslestirilmez()
    {
        var e = HocaEslestirici.Eslestir(
            Veri(new KaynakHoca("3301151", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani)),
            Bolum, [Kisi("Ayşe Yıldız", "a1@selcuk.edu.tr"), Kisi("Ayse Yildiz", "a2@selcuk.edu.tr")]);

        e.EslesenHoca.Should().Be(0);
        e.Veri.Atamalar.Should().BeEmpty();
        e.EpostaGerekenler.Should().ContainSingle().Which.Neden.Should().Be(HocaEslestirici.BirdenCok);
    }

    [Fact]
    public async Task Eksik_eposta_sablonu_doldurulup_excel_aktarimiyla_okunur_eposta_yalniz_personel_sayfasina_yazilir()
    {
        var ayse = Kisi("Ayşe Yıldız", "ayse@selcuk.edu.tr");
        var e = HocaEslestirici.Eslestir(
            Veri(new KaynakHoca("3301151", "DR. ÖĞRETİM ÜYESİ AYŞE YILDIZ", AtamaRolu.OgretimElemani),
                new("3301151", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani),
                new("3301152", "DOÇ.DR. ZEYNEP KAYA ÖZTÜRK", AtamaRolu.OgretimElemani)),
            Bolum, [ayse]);
        var kaynak = new ExcelDersVeriKaynagi();
        var sablon = kaynak.Doldurulmus(HocaEslestirici.SablonVerisi(e), "eksik.xlsx");
        sablon.DosyaAdi.Should().Be("eksik.xlsx");

        // Doldurulmadan yüklenirse: e-postasız hocaya hesap açılmaz, hata verir.
        var bos = await kaynak.OkuAsync(new DersKaynagiIstegi(new MemoryStream(sablon.Icerik), "eksik.xlsx"));
        bos.Hatalar.Should().Contain(h => h.Sayfa == ExcelSayfalari.Personel && h.Mesaj.Contains("E-posta"));
        bos.Dersler.Select(d => d.Kod).Should().Equal("3301151", "3301152");
        bos.Ciktilar.Should().ContainSingle();

        // Bölüm başkanı Personel sayfasında e-posta ve personel numarasını doldurur.
        using var kitap = new XLWorkbook(new MemoryStream(sablon.Icerik));
        var personel = kitap.Worksheet(ExcelSayfalari.Personel);
        var satir = personel.RowsUsed().Single(r => r.Cell(1).GetString() == "Zeynep Kaya Öztürk");
        satir.Cell(2).Value = "zeynep@selcuk.edu.tr";
        satir.Cell(3).Value = "12345";
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);

        var dolu = await kaynak.OkuAsync(new DersKaynagiIstegi(new MemoryStream(akis.ToArray()), "eksik.xlsx"));

        dolu.Hatalar.Should().BeEmpty();
        dolu.Personel.Select(p => (p.AdSoyad, p.Eposta, p.Unvan)).Should().BeEquivalentTo(new[]
        {
            ("Ayşe Yıldız", "ayse@selcuk.edu.tr", (string?)"Dr. Öğr. Üyesi"), ("Zeynep Kaya Öztürk", "zeynep@selcuk.edu.tr", "Doç. Dr."),
        });
        dolu.Atamalar.Select(a => (a.DersKodu, a.Eposta)).Should().BeEquivalentTo(new[]
        {
            ("3301151", "ayse@selcuk.edu.tr"), ("3301151", "zeynep@selcuk.edu.tr"), ("3301152", "zeynep@selcuk.edu.tr"),
        });
    }
}

/// <summary>Arka planda kaynak okuma: ilerleme, sonuç, bölüm ayrımı ve hata mesajı.</summary>
public class KaynakOkumaIsleriTestleri
{
    private sealed class SahteKaynak(Func<IProgress<KaynakIlerlemesi>?, Task<DersVerisi>> oku) : IDersVeriKaynagi
    {
        public string Kod => "sahte";

        public string Ad => "Sahte kaynak";

        public Task<DersVerisi> OkuAsync(DersKaynagiIstegi istek, IProgress<KaynakIlerlemesi>? ilerleme = null, CancellationToken ct = default) => oku(ilerleme);
    }

    private static readonly DersVerisi BosVeri = new([], [], [], [], []);

    private static async Task<KaynakOkumaDurumu> BekleAsync(IKaynakOkumaIsleri isler, Guid id, Guid bolum)
    {
        for (var i = 0; i < 200; i++)
        {
            var d = isler.Durum(id, bolum)!;
            if (d.Durum != OkumaDurumu.Calisiyor)
            {
                return d;
            }

            await Task.Delay(10);
        }

        throw new TimeoutException();
    }

    [Fact]
    public async Task Ilerleme_izlenir_biten_okumanin_verisi_yalniz_kendi_bolumunden_alinir_ikinci_istek_calisani_doner()
    {
        var devam = new TaskCompletionSource();
        var kaynak = new SahteKaynak(async p =>
        {
            p?.Report(new KaynakIlerlemesi(0, 4));
            p?.Report(new KaynakIlerlemesi(2, 4));
            await devam.Task;
            p?.Report(new KaynakIlerlemesi(4, 4));
            return BosVeri;
        });
        var isler = new KaynakOkumaIsleri(TimeProvider.System, NullLogger<KaynakOkumaIsleri>.Instance);
        var bolum = Guid.NewGuid();

        var ilk = isler.Baslat(bolum, kaynak, new DersKaynagiIstegi(), "etiket");
        var ikinci = isler.Baslat(bolum, kaynak, new DersKaynagiIstegi(), "etiket");
        await Task.Delay(50);

        ikinci.Id.Should().Be(ilk.Id);
        isler.Durum(ilk.Id, bolum).Should().Match<KaynakOkumaDurumu>(d => d.Durum == OkumaDurumu.Calisiyor && d.Kontrol == 2 && d.Toplam == 4);
        isler.Sonuc(ilk.Id, bolum).Should().BeNull();
        devam.SetResult();

        var son = await BekleAsync(isler, ilk.Id, bolum);
        son.Should().Be(new KaynakOkumaDurumu(ilk.Id, "Sahte kaynak", OkumaDurumu.Bitti, 4, 4, null));
        isler.Sonuc(ilk.Id, bolum).Should().Be(new KaynakOkumaSonucu(BosVeri, "Sahte kaynak", "etiket"));
        isler.Durum(ilk.Id, Guid.NewGuid()).Should().BeNull();
        isler.Sonuc(ilk.Id, Guid.NewGuid()).Should().BeNull();
    }

    [Fact]
    public async Task Kaynak_hatasi_turkce_mesajla_doner()
    {
        var kaynak = new SahteKaynak(_ => throw new Sds.Domain.IsKuraliHatasi("Bologna sitesine ulaşılamadı."));
        var isler = new KaynakOkumaIsleri(TimeProvider.System, NullLogger<KaynakOkumaIsleri>.Instance);
        var bolum = Guid.NewGuid();

        var d = isler.Baslat(bolum, kaynak, new DersKaynagiIstegi(), "etiket");

        (await BekleAsync(isler, d.Id, bolum)).Should().Match<KaynakOkumaDurumu>(x => x.Durum == OkumaDurumu.Hata && x.Hata == "Bologna sitesine ulaşılamadı.");
        isler.Sonuc(d.Id, bolum).Should().BeNull();
    }
}
