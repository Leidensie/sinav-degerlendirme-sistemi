using FluentAssertions;
using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Kurum;
using Sds.Domain.Sinavlar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.Dersler;

public class DersServisiTestleri
{
    private readonly SahteAltyapi _a = new();
    private readonly SahteDersAltyapi _d = new();
    private readonly Kullanici _hoca;
    private readonly Kullanici _baskan;
    private static readonly Guid Bolum = VarsayilanKurum.BolumId;

    public DersServisiTestleri()
    {
        _hoca = _a.KullaniciEkle("hoca@selcuk.edu.tr");
        _baskan = _a.KullaniciEkle("baskan@selcuk.edu.tr", rol: Rol.BolumBaskani);
        foreach (var (yil, donem) in new[] { ("2026-2027", Donem.Guz), ("2026-2027", Donem.Bahar), ("2025-2026", Donem.Guz), ("2019-2020", Donem.Guz) })
        {
            _d.Donemler.Add(new AkademikDonem(AkademikYil.Ayristir(yil), donem));
        }
    }

    private DersServisi Servis() => new(_d, _d, _d, _a, _a, _a, AkademikTakvimKurali.Varsayilan, _a.Saat);

    private static DersOlusturIstegi Istek(string kod = "bil301", string yil = "2026-2027", Donem donem = Donem.Guz) =>
        new(kod, "Veri Yapıları", yil, donem, OgretimTuru.NormalOgretim, 2);

    /// <summary>Bölüm başkanı dersi açar ve <paramref name="egitmen"/>'i eğitmen olarak atar.</summary>
    private Task<DersOzetiDto> AcAsync(Kullanici egitmen, DersOlusturIstegi istek) =>
        Servis().OlusturAsync(Bolum, _baskan.Id, istek with { EgitmenId = egitmen.Id });

    [Fact]
    public async Task Bolum_baskani_dersi_acar_secilen_egitmen_atanir()
    {
        var dto = await AcAsync(_hoca, Istek());

        dto.Kod.Should().Be("BIL301");
        dto.Ad.Should().Be("Veri Yapıları");
        dto.Yil.Should().Be("2026-2027");
        dto.Donem.Should().Be(Donem.Guz);
        dto.OgretimTuru.Should().Be(OgretimTuru.NormalOgretim);
        dto.Sinif.Should().Be(2);

        var ders = _d.Dersler.Should().ContainSingle().Subject;
        ders.EgitmenMi(_hoca.Id).Should().BeTrue();
        ders.EgitmenMi(_baskan.Id).Should().BeFalse("dersi açan başkan eğitmen olmaz");
        ders.OlusturanId.Should().Be(_baskan.Id);
        ders.BolumId.Should().Be(Bolum);
        ders.OlusturmaTarihi.Should().Be(_a.Saat.Simdi);
        _d.Donemler.Should().HaveCount(4, "dönem eklenmez, Dekanlık açar");
        _a.KaydetSayisi.Should().Be(1);
    }

    [Fact]
    public async Task Ayni_donemdeki_ikinci_ders_var_olan_akademik_donemi_kullanir()
    {
        await AcAsync(_hoca, Istek("BIL301"));
        await AcAsync(_hoca, Istek("BIL302"));
        await AcAsync(_hoca, Istek("BIL303", donem: Donem.Bahar));

        _d.Donemler.Should().HaveCount(4);
        _d.Dersler.Select(x => x.AkademikDonemId).Distinct().Should().HaveCount(2);
    }

    [Fact]
    public async Task Acilmamis_ya_da_kapali_doneme_ders_eklenemez()
    {
        var acilmamis = () => AcAsync(_hoca, Istek(yil: "2024-2025"));
        await acilmamis.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("2024-2025 Güz dönemi henüz açılmamış*Dekanlık*");

        _d.Donemler.Single(d => d.Yil == "2026-2027" && d.Donem == Donem.Bahar).DurumDegistir(AkademikDonemDurumu.Kapali);
        var kapali = () => AcAsync(_hoca, Istek(donem: Donem.Bahar));
        await kapali.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*kapatılmış; yeni ders eklenemez.");
        _d.Dersler.Should().BeEmpty();
    }

    [Fact]
    public async Task Egitmen_bolumun_aktif_ogretim_elemani_olmali()
    {
        var yardimci = _a.KullaniciEkle("yardimci@selcuk.edu.tr", rol: Rol.Yardimci);
        var baskaBolum = new Kullanici("Başka", "baska@selcuk.edu.tr", "9", null, Rol.OgretimElemani, "h", bolumId: Guid.NewGuid());
        _a.Kullanicilar.Add(baskaBolum);

        await FluentActions.Awaiting(() => AcAsync(yardimci, Istek())).Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*öğretim elemanı*");
        await FluentActions.Awaiting(() => AcAsync(baskaBolum, Istek())).Should().ThrowAsync<YetkisizHatasi>();
        var egitmensiz = await Servis().OlusturAsync(Bolum, _baskan.Id, Istek("BIL999"));
        _d.Dersler.Single(d => d.Id == egitmensiz.Id).Egitmenler.Should().BeEmpty();
    }

    [Fact]
    public async Task Ayni_donemde_ayni_kodla_ikinci_ders_acilamaz_baska_donemde_acilabilir()
    {
        await AcAsync(_hoca, Istek("BIL301"));
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr");

        var islem = () => AcAsync(baskaHoca, Istek(" bil301 "));

        await islem.Should().ThrowAsync<IsKuraliHatasi>()
            .WithMessage("2026-2027 Güz döneminde BIL301 kodlu bir ders zaten var.");
        await AcAsync(_hoca, Istek("BIL301", donem: Donem.Bahar));
        await AcAsync(_hoca, Istek("BIL301", yil: "2025-2026"));
        _d.Dersler.Should().HaveCount(3);
    }

    [Theory]
    [InlineData("2026")]
    [InlineData("")]
    public async Task Gecersiz_akademik_yil_reddedilir(string yil)
    {
        var islem = () => AcAsync(_hoca, Istek(yil: yil));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Akademik yıl*");
        _d.Dersler.Should().BeEmpty();
    }

    [Fact]
    public async Task Gecersiz_donem_reddedilir()
    {
        var islem = () => AcAsync(_hoca, Istek(donem: (Donem)7));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Dönem geçersiz.");
    }

    [Fact]
    public async Task Ders_listesi_yalnizca_kullanicinin_secili_yildaki_derslerini_donem_ve_koda_gore_doner()
    {
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr");
        await AcAsync(_hoca, Istek("BIL402", donem: Donem.Bahar));
        await AcAsync(_hoca, Istek("BIL302"));
        await AcAsync(_hoca, Istek("BIL101"));
        await AcAsync(_hoca, Istek("BIL999", yil: "2025-2026"));
        await AcAsync(baskaHoca, Istek("MAT101"));

        var liste = await Servis().ListeleAsync(_hoca.Id, "2026-2027");

        liste.Select(x => x.Kod).Should().Equal("BIL101", "BIL302", "BIL402");
        (await Servis().ListeleAsync(baskaHoca.Id, "2026-2027")).Select(x => x.Kod).Should().Equal("MAT101");
        (await Servis().ListeleAsync(_hoca.Id, "2025-2026")).Select(x => x.Kod).Should().Equal("BIL999");
    }

    [Fact]
    public async Task Ders_listesinde_gecersiz_yil_reddedilir()
    {
        var islem = () => Servis().ListeleAsync(_hoca.Id, "abc");

        await islem.Should().ThrowAsync<IsKuraliHatasi>();
    }

    [Fact]
    public async Task Yil_secenekleri_guncel_yili_gecmis_yillari_ve_kullanicinin_eski_ders_yillarini_icerir()
    {
        await AcAsync(_hoca, Istek(yil: "2019-2020"));

        var yillar = await Servis().AkademikYillarAsync(_hoca.Id);

        yillar.GuncelYil.Should().Be("2026-2027");
        yillar.GuncelDonem.Should().Be(Donem.Guz);
        yillar.Yillar.Should().Equal("2026-2027", "2025-2026", "2024-2025", "2023-2024", "2022-2023", "2019-2020");
    }

    [Fact]
    public async Task Guncel_donem_Turkiye_saatine_gore_hesaplanir()
    {
        // UTC 31 Ağustos 22:00 = Türkiye'de 1 Eylül 01:00 → yeni akademik yıl başlamıştır.
        _a.Saat.Simdi = new DateTimeOffset(2026, 8, 31, 22, 0, 0, TimeSpan.Zero);

        var yillar = await Servis().AkademikYillarAsync(_hoca.Id);

        yillar.GuncelYil.Should().Be("2026-2027");
        yillar.GuncelDonem.Should().Be(Donem.Guz);
    }

    [Fact]
    public async Task Ders_detayi_egitmenleri_sinav_kartlarini_ve_kapali_donem_degerlendirmesini_doner()
    {
        var dto = await AcAsync(_hoca, Istek());
        var ikinci = _a.KullaniciEkle("ikinci@selcuk.edu.tr");
        _d.Dersler.Single().EgitmenEkle(ikinci.Id);

        var detay = await Servis().DetayAsync(dto.Id, _hoca.Id);

        detay.Kod.Should().Be("BIL301");
        detay.Yil.Should().Be("2026-2027");
        detay.Egitmenler.Select(e => e.Id).Should().BeEquivalentTo([_hoca.Id, ikinci.Id]);
        detay.Egitmenler.Should().OnlyContain(e => e.AdSoyad == "Ali Deneme");
        detay.Sinavlar.Select(s => s.Tur).Should().Equal(SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme);
        detay.Sinavlar.Should().OnlyContain(s => !s.SinavVar);
        detay.DonemDegerlendirmeAcik.Should().BeFalse();
        detay.DonemDegerlendirmeAciklamasi.Should().Be(DonemDegerlendirmeKurali.KapaliAciklamasi);
        detay.Silinebilir.Should().BeTrue();
    }

    [Fact]
    public async Task Ders_detayi_girilen_sinavlari_ve_acilan_donem_degerlendirmesini_gosterir()
    {
        var dto = await AcAsync(_hoca, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Vize);
        _d.SinavEkle(dto.Id, SinavTuru.Final);

        var detay = await Servis().DetayAsync(dto.Id, _hoca.Id);

        detay.Sinavlar.Where(s => s.SinavVar).Select(s => s.Tur).Should().Equal(SinavTuru.Vize, SinavTuru.Final);
        detay.DonemDegerlendirmeAcik.Should().BeTrue();
        detay.DonemDegerlendirmeAciklamasi.Should().BeNull();
        detay.Silinebilir.Should().BeFalse();
    }

    [Fact]
    public async Task Taslak_sinav_kartta_gorunur_ama_donem_degerlendirmesini_acmaz_dersin_silinmesini_engeller()
    {
        var dto = await AcAsync(_hoca, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Vize);
        _d.SinavEkle(dto.Id, SinavTuru.Final, SinavDurumu.Taslak);

        var detay = await Servis().DetayAsync(dto.Id, _hoca.Id);

        var final = detay.Sinavlar.Single(s => s.Tur == SinavTuru.Final);
        final.SinavVar.Should().BeTrue();
        final.Durum.Should().Be(SinavDurumu.Taslak);
        final.Format.Should().Be(SinavFormati.CoktanSecmeli);
        final.TamamlananAdim.Should().Be(1);
        detay.Sinavlar.Single(s => s.Tur == SinavTuru.Butunleme).Durum.Should().BeNull();
        detay.DonemDegerlendirmeAcik.Should().BeFalse();
        detay.Silinebilir.Should().BeFalse();
    }

    [Fact]
    public async Task Ders_adi_ogretim_turu_ve_sinifi_guncellenir()
    {
        var dto = await AcAsync(_hoca, Istek());

        var guncel = await Servis().GuncelleAsync(Bolum, dto.Id, new DersGuncelleIstegi(" Algoritmalar ", null, 4));

        guncel.Ad.Should().Be("Algoritmalar");
        guncel.OgretimTuru.Should().BeNull();
        guncel.Sinif.Should().Be(4);
        guncel.Kod.Should().Be("BIL301");
        guncel.Yil.Should().Be("2026-2027");
        _a.KaydetSayisi.Should().Be(2);
    }

    [Fact]
    public async Task Gecersiz_guncelleme_kaydedilmez()
    {
        var dto = await AcAsync(_hoca, Istek());

        var islem = () => Servis().GuncelleAsync(Bolum, dto.Id, new DersGuncelleIstegi("", null, null));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Ders adı boş olamaz.");
        _a.KaydetSayisi.Should().Be(1);
        var olmayan = () => Servis().GuncelleAsync(Bolum, Guid.NewGuid(), new DersGuncelleIstegi("Ad", null, null));
        await olmayan.Should().ThrowAsync<YetkisizHatasi>();
        var baskaBolum = () => Servis().GuncelleAsync(Guid.NewGuid(), dto.Id, new DersGuncelleIstegi("Ad", null, null));
        await baskaBolum.Should().ThrowAsync<YetkisizHatasi>().WithMessage("Bu ders bölümünüze ait değil.");
    }

    [Fact]
    public async Task Sinavi_olmayan_ders_silinir()
    {
        var dto = await AcAsync(_hoca, Istek());

        await Servis().SilAsync(Bolum, dto.Id);

        _d.Dersler.Should().BeEmpty();
        _a.KaydetSayisi.Should().Be(2);
    }

    [Fact]
    public async Task Sinavi_olan_ders_silinemez()
    {
        var dto = await AcAsync(_hoca, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Butunleme, SinavDurumu.Taslak);

        var islem = () => Servis().SilAsync(Bolum, dto.Id);

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*Bütünleme*silinemez*");
        _d.Dersler.Should().ContainSingle();
    }

    [Fact]
    public async Task Olmayan_ders_silinemez()
    {
        var islem = () => Servis().SilAsync(Bolum, Guid.NewGuid());

        await islem.Should().ThrowAsync<YetkisizHatasi>();
    }

    [Fact]
    public async Task Olmayan_dersin_detayi_bulunamadi_hatasi_verir()
    {
        var islem = () => Servis().DetayAsync(Guid.NewGuid(), _hoca.Id);

        await islem.Should().ThrowAsync<BulunamadiHatasi>().WithMessage("Ders bulunamadı.");
    }

    [Fact]
    public async Task Derse_yalnizca_egitmenleri_ve_yardimcilari_erisebilir()
    {
        var dto = await AcAsync(_hoca, Istek());
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr", rol: Rol.OgretimElemani | Rol.Dekanlik);
        var yardimci = _a.KullaniciEkle("yardimci@selcuk.edu.tr", rol: Rol.Yardimci);
        await Servis().YardimciEkleAsync(dto.Id, yardimci.Id, _hoca.Id);

        (await Servis().ErisimAsync(dto.Id, _hoca.Id)).Should().Be(DersteRol.Egitmen);
        (await Servis().ErisimAsync(dto.Id, yardimci.Id)).Should().Be(DersteRol.Yardimci);
        (await Servis().ErisimAsync(dto.Id, baskaHoca.Id)).Should().BeNull();
        (await Servis().ErisimAsync(dto.Id, _baskan.Id)).Should().BeNull("bölüm başkanı dersin eğitmeni değil");
        (await Servis().ErisimAsync(Guid.NewGuid(), _hoca.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Yardimci_panoda_ve_detayda_roluyle_gorunur()
    {
        var dto = await AcAsync(_hoca, Istek());
        var yardimci = _a.KullaniciEkle("yardimci@selcuk.edu.tr", rol: Rol.Yardimci);
        await Servis().YardimciEkleAsync(dto.Id, yardimci.Id, _hoca.Id);

        (await Servis().ListeleAsync(yardimci.Id, "2026-2027")).Should().ContainSingle().Which.Rol.Should().Be(DersteRol.Yardimci);
        (await Servis().ListeleAsync(_hoca.Id, "2026-2027")).Should().ContainSingle().Which.Rol.Should().Be(DersteRol.Egitmen);
        var detay = await Servis().DetayAsync(dto.Id, yardimci.Id);
        detay.Rolum.Should().Be(DersteRol.Yardimci);
        detay.Yardimcilar.Select(y => y.Id).Should().Equal(yardimci.Id);
        detay.BolumAdi.Should().Be(VarsayilanKurum.BolumAdi);
        var atama = _d.Dersler.Single().Yardimcilar.Single();
        atama.AtayanId.Should().Be(_hoca.Id);
        atama.Tarih.Should().Be(_a.Saat.Simdi);
    }

    [Fact]
    public async Task Yardimci_yalniz_bolumun_aktif_yardimcilarindan_atanir()
    {
        var dto = await AcAsync(_hoca, Istek());
        var hoca2 = _a.KullaniciEkle("hoca2@selcuk.edu.tr");
        var yardimci = _a.KullaniciEkle("yardimci@selcuk.edu.tr", rol: Rol.Yardimci);
        var pasif = _a.KullaniciEkle("pasif@selcuk.edu.tr", rol: Rol.Yardimci);
        pasif.Pasiflestir();
        var baskaBolum = new Kullanici("Başka", "baska@selcuk.edu.tr", "9", null, Rol.Yardimci, "h", bolumId: Guid.NewGuid());
        _a.Kullanicilar.Add(baskaBolum);

        (await Servis().YardimciAdaylariAsync(dto.Id)).Select(a => a.Id).Should().Equal(yardimci.Id);
        foreach (var k in new[] { hoca2, pasif, baskaBolum })
        {
            await FluentActions.Awaiting(() => Servis().YardimciEkleAsync(dto.Id, k.Id, _hoca.Id)).Should().ThrowAsync<IsKuraliHatasi>();
        }

        await Servis().YardimciEkleAsync(dto.Id, yardimci.Id, _hoca.Id);
        await FluentActions.Awaiting(() => Servis().YardimciEkleAsync(dto.Id, yardimci.Id, _hoca.Id)).Should().ThrowAsync<IsKuraliHatasi>()
            .WithMessage("Bu kişi zaten dersin yardımcısı.");
        (await Servis().YardimciAdaylariAsync(dto.Id)).Should().BeEmpty();
        (await Servis().YardimciCikarAsync(dto.Id, yardimci.Id)).Should().BeEmpty();
        _d.Dersler.Single().YardimciMi(yardimci.Id).Should().BeFalse();
    }

    [Fact]
    public async Task Arsivlenmis_donemin_dersi_bolum_baskani_tarafindan_degistirilemez()
    {
        var dto = await AcAsync(_hoca, Istek());
        var donem = _d.Donemler.Single(d => d.Yil == "2026-2027" && d.Donem == Donem.Guz);
        donem.DurumDegistir(AkademikDonemDurumu.Kapali);
        donem.DurumDegistir(AkademikDonemDurumu.Arsiv);

        var islem = () => Servis().GuncelleAsync(Bolum, dto.Id, new DersGuncelleIstegi("Yeni", null, null));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*arşivlenmiş*");
        (await Servis().DetayAsync(dto.Id, _hoca.Id)).DonemDurumu.Should().Be(AkademikDonemDurumu.Arsiv);
    }
}
