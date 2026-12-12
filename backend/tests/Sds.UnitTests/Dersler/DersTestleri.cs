using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;

namespace Sds.UnitTests.Dersler;

public class DersTestleri
{
    private static readonly Guid Hoca = Guid.NewGuid();
    private static readonly DateTimeOffset Zaman = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);

    private static Ders YeniDers(string kod = "BİL301", string ad = "Veri Yapıları", int? sinif = null) =>
        new(kod, ad, Guid.NewGuid(), Guid.NewGuid(), OgretimTuru.NormalVeIkinciOgretim, sinif, Hoca, Zaman, egitmenId: Hoca);

    [Theory]
    [InlineData("bil301", "BIL301")]
    [InlineData("BİL301", "BIL301")]
    [InlineData("BIL301", "BIL301")]
    [InlineData("bıl301", "BIL301")]
    [InlineData("  bil   301 ", "BIL 301")]
    [InlineData("büm-1001", "BUM-1001")]
    [InlineData("şğüöçı", "SGUOCI")]
    [InlineData("ŞĞÜÖÇİ", "SGUOCI")]
    [InlineData("3301258", "3301258")]
    public void Ders_kodu_ASCII_buyuk_harfe_cevrilir_ve_bosluklar_sadelesir(string ham, string beklenen)
    {
        DersKodu.Normallestir(ham).Should().Be(beklenen);
    }

    [Fact]
    public void Turkce_ve_ASCII_yazilisi_ayni_kod_sayilir()
    {
        new[] { "bil301", "BİL301", "BIL301", "Bil301" }.Select(DersKodu.Normallestir).Distinct().Should().ContainSingle();
    }

    [Theory]
    [InlineData("3301258")]
    [InlineData("12")]
    public void Yalnizca_rakamdan_olusan_kod_gecerlidir(string kod)
    {
        YeniDers(kod).Kod.Should().Be(kod);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("B")]
    [InlineData("BIL301/2")]
    [InlineData("BIL_301")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTU")]
    public void Gecersiz_ders_kodu_reddedilir(string kod)
    {
        var islem = () => YeniDers(kod);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("Ders kodu*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Ders_adi_bos_olamaz(string ad)
    {
        var islem = () => YeniDers(ad: ad);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("Ders adı boş olamaz.");
    }

    [Fact]
    public void Ders_adi_200_karakteri_gecemez()
    {
        var islem = () => YeniDers(ad: new string('a', 201));
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("Ders adı en fazla 200 karakter olabilir.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void Sinif_1_ile_6_arasinda_olmali(int sinif)
    {
        var islem = () => YeniDers(sinif: sinif);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("Sınıf 1 ile 6 arasında olmalıdır.");
    }

    [Fact]
    public void Dersi_olusturan_kisi_egitmen_olur()
    {
        var ders = YeniDers(kod: " bil301 ", ad: "  Veri Yapıları ", sinif: 3);

        ders.Kod.Should().Be("BIL301");
        ders.Ad.Should().Be("Veri Yapıları");
        ders.Sinif.Should().Be(3);
        ders.OlusturanId.Should().Be(Hoca);
        ders.OlusturmaTarihi.Should().Be(Zaman);
        ders.Egitmenler.Should().ContainSingle().Which.KullaniciId.Should().Be(Hoca);
        ders.EgitmenMi(Hoca).Should().BeTrue();
        ders.EgitmenMi(Guid.NewGuid()).Should().BeFalse();
    }

    [Fact]
    public void Ad_ogretim_turu_ve_sinif_guncellenir_kod_ve_donem_degismez()
    {
        var ders = YeniDers(sinif: 3);
        var kod = ders.Kod;
        var donem = ders.AkademikDonemId;

        ders.Guncelle("  Algoritmalar ", OgretimTuru.IkinciOgretim, null);

        ders.Ad.Should().Be("Algoritmalar");
        ders.OgretimTuru.Should().Be(OgretimTuru.IkinciOgretim);
        ders.Sinif.Should().BeNull();
        ders.Kod.Should().Be(kod);
        ders.AkademikDonemId.Should().Be(donem);
    }

    [Fact]
    public void Guncellemede_de_ayni_kurallar_gecerlidir()
    {
        var ders = YeniDers();

        ders.Invoking(d => d.Guncelle(" ", null, null)).Should().Throw<IsKuraliHatasi>().WithMessage("Ders adı boş olamaz.");
        ders.Invoking(d => d.Guncelle("Ad", null, 9)).Should().Throw<IsKuraliHatasi>().WithMessage("Sınıf 1 ile 6 arasında olmalıdır.");
        ders.Invoking(d => d.Guncelle("Ad", (OgretimTuru)42, null)).Should().Throw<IsKuraliHatasi>().WithMessage("Öğretim türü geçersiz.");
        ders.Ad.Should().Be("Veri Yapıları");
    }

    [Fact]
    public void Sinavi_olmayan_ders_silinebilir_sinavi_olan_silinemez()
    {
        DersSilmeKurali.SilinebilirMi([]).Should().BeTrue();
        DersSilmeKurali.SilinebilirMi([SinavTuru.Final]).Should().BeFalse();

        var islem = () => DersSilmeKurali.Denetle([SinavTuru.Vize, SinavTuru.Final]);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("*Vize, Final*silinemez*");
        DersSilmeKurali.Denetle([]);
    }

    [Fact]
    public void Ayni_egitmen_iki_kez_eklenmez()
    {
        var ders = YeniDers();
        var diger = Guid.NewGuid();

        ders.EgitmenEkle(diger);
        ders.EgitmenEkle(diger);
        ders.EgitmenEkle(Hoca);

        ders.Egitmenler.Select(e => e.KullaniciId).Should().BeEquivalentTo([Hoca, diger]);
    }
}
