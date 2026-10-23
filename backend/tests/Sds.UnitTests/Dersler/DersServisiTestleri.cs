using FluentAssertions;
using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Sinavlar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.Dersler;

public class DersServisiTestleri
{
    private readonly SahteAltyapi _a = new();
    private readonly SahteDersAltyapi _d = new();
    private readonly Kullanici _hoca;

    public DersServisiTestleri()
    {
        _hoca = _a.KullaniciEkle("hoca@selcuk.edu.tr");
    }

    private DersServisi Servis() => new(_d, _d, _d, _a, _a, AkademikTakvimKurali.Varsayilan, _a.Saat);

    private static DersOlusturIstegi Istek(string kod = "bil301", string yil = "2026-2027", Donem donem = Donem.Guz) =>
        new(kod, "Veri Yapıları", yil, donem, OgretimTuru.NormalOgretim, 2);

    [Fact]
    public async Task Ders_olusturulur_olusturan_egitmen_olur_ve_akademik_donem_eklenir()
    {
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());

        dto.Kod.Should().Be("BIL301");
        dto.Ad.Should().Be("Veri Yapıları");
        dto.Yil.Should().Be("2026-2027");
        dto.Donem.Should().Be(Donem.Guz);
        dto.OgretimTuru.Should().Be(OgretimTuru.NormalOgretim);
        dto.Sinif.Should().Be(2);

        var ders = _d.Dersler.Should().ContainSingle().Subject;
        ders.EgitmenMi(_hoca.Id).Should().BeTrue();
        ders.OlusturmaTarihi.Should().Be(_a.Saat.Simdi);
        _d.Donemler.Should().ContainSingle(x => x.Yil == "2026-2027" && x.Donem == Donem.Guz);
        _a.KaydetSayisi.Should().Be(1);
    }

    [Fact]
    public async Task Ayni_donemdeki_ikinci_ders_var_olan_akademik_donemi_kullanir()
    {
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL301"));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL302"));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL303", donem: Donem.Bahar));

        _d.Donemler.Should().HaveCount(2);
        _d.Dersler.Select(x => x.AkademikDonemId).Distinct().Should().HaveCount(2);
    }

    [Fact]
    public async Task Ayni_donemde_ayni_kodla_ikinci_ders_acilamaz_baska_donemde_acilabilir()
    {
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL301"));
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr");

        var islem = () => Servis().OlusturAsync(baskaHoca.Id, Istek(" bil301 "));

        await islem.Should().ThrowAsync<IsKuraliHatasi>()
            .WithMessage("2026-2027 Güz döneminde BIL301 kodlu bir ders zaten var.*eğitmen*");
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL301", donem: Donem.Bahar));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL301", yil: "2025-2026"));
        _d.Dersler.Should().HaveCount(3);
    }

    [Theory]
    [InlineData("2026")]
    [InlineData("")]
    public async Task Gecersiz_akademik_yil_reddedilir(string yil)
    {
        var islem = () => Servis().OlusturAsync(_hoca.Id, Istek(yil: yil));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Akademik yıl*");
        _d.Dersler.Should().BeEmpty();
        _d.Donemler.Should().BeEmpty();
    }

    [Fact]
    public async Task Gecersiz_donem_reddedilir()
    {
        var islem = () => Servis().OlusturAsync(_hoca.Id, Istek(donem: (Donem)7));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Dönem geçersiz.");
    }

    [Fact]
    public async Task Ders_listesi_yalnizca_kullanicinin_secili_yildaki_derslerini_donem_ve_koda_gore_doner()
    {
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr");
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL402", donem: Donem.Bahar));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL302"));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL101"));
        await Servis().OlusturAsync(_hoca.Id, Istek("BIL999", yil: "2025-2026"));
        await Servis().OlusturAsync(baskaHoca.Id, Istek("MAT101"));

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
        await Servis().OlusturAsync(_hoca.Id, Istek(yil: "2019-2020"));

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
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());
        var ikinci = _a.KullaniciEkle("ikinci@selcuk.edu.tr");
        _d.Dersler.Single().EgitmenEkle(ikinci.Id);

        var detay = await Servis().DetayAsync(dto.Id);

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
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Vize);
        _d.SinavEkle(dto.Id, SinavTuru.Final);

        var detay = await Servis().DetayAsync(dto.Id);

        detay.Sinavlar.Where(s => s.SinavVar).Select(s => s.Tur).Should().Equal(SinavTuru.Vize, SinavTuru.Final);
        detay.DonemDegerlendirmeAcik.Should().BeTrue();
        detay.DonemDegerlendirmeAciklamasi.Should().BeNull();
        detay.Silinebilir.Should().BeFalse();
    }

    [Fact]
    public async Task Taslak_sinav_kartta_gorunur_ama_donem_degerlendirmesini_acmaz_dersin_silinmesini_engeller()
    {
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Vize);
        _d.SinavEkle(dto.Id, SinavTuru.Final, SinavDurumu.Taslak);

        var detay = await Servis().DetayAsync(dto.Id);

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
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());

        var guncel = await Servis().GuncelleAsync(dto.Id, new DersGuncelleIstegi(" Algoritmalar ", null, 4));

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
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());

        var islem = () => Servis().GuncelleAsync(dto.Id, new DersGuncelleIstegi("", null, null));

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("Ders adı boş olamaz.");
        _a.KaydetSayisi.Should().Be(1);
        var olmayan = () => Servis().GuncelleAsync(Guid.NewGuid(), new DersGuncelleIstegi("Ad", null, null));
        await olmayan.Should().ThrowAsync<BulunamadiHatasi>();
    }

    [Fact]
    public async Task Sinavi_olmayan_ders_silinir()
    {
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());

        await Servis().SilAsync(dto.Id);

        _d.Dersler.Should().BeEmpty();
        _a.KaydetSayisi.Should().Be(2);
    }

    [Fact]
    public async Task Sinavi_olan_ders_silinemez()
    {
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());
        _d.SinavEkle(dto.Id, SinavTuru.Butunleme, SinavDurumu.Taslak);

        var islem = () => Servis().SilAsync(dto.Id);

        await islem.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*Bütünleme*silinemez*");
        _d.Dersler.Should().ContainSingle();
    }

    [Fact]
    public async Task Olmayan_ders_silinemez()
    {
        var islem = () => Servis().SilAsync(Guid.NewGuid());

        await islem.Should().ThrowAsync<BulunamadiHatasi>();
    }

    [Fact]
    public async Task Olmayan_dersin_detayi_bulunamadi_hatasi_verir()
    {
        var islem = () => Servis().DetayAsync(Guid.NewGuid());

        await islem.Should().ThrowAsync<BulunamadiHatasi>().WithMessage("Ders bulunamadı.");
    }

    [Fact]
    public async Task Derse_yalnizca_egitmenleri_erisebilir()
    {
        var dto = await Servis().OlusturAsync(_hoca.Id, Istek());
        var baskaHoca = _a.KullaniciEkle("baska@selcuk.edu.tr", rol: Rol.OgretimUyesi | Rol.Admin);

        (await Servis().ErisebilirMiAsync(dto.Id, _hoca.Id)).Should().BeTrue();
        (await Servis().ErisebilirMiAsync(dto.Id, baskaHoca.Id)).Should().BeFalse();
        (await Servis().ErisebilirMiAsync(Guid.NewGuid(), _hoca.Id)).Should().BeFalse();
    }
}
