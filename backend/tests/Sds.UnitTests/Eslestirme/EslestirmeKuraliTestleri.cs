using FluentAssertions;
using Sds.Domain.Eslestirme;

namespace Sds.UnitTests.Eslestirme;

public class EslestirmeKuraliTestleri
{
    private static EslestirmeAdayi A(string no) => new(Guid.NewGuid(), no);

    [Fact]
    public void Numarasi_birebir_tutan_kayitlar_eslesir()
    {
        var o1 = A("233301014");
        var o2 = A("003301090");
        var o3 = A("BOS-01");
        var l1 = A("003301090");
        var l2 = A("233301014");
        var l3 = A("233301099");

        var ciftler = EslestirmeKurali.TamEslesmeler([o1, o2, o3], [l1, l2, l3]);

        ciftler.Should().BeEquivalentTo([new EslesmeCifti(o1.Id, l2.Id), new EslesmeCifti(o2.Id, l1.Id)]);
    }

    [Fact]
    public void Optikte_iki_kez_gecen_numara_otomatik_eslesmez()
    {
        var ciftler = EslestirmeKurali.TamEslesmeler([A("233301014"), A("233301014")], [A("233301014")]);

        ciftler.Should().BeEmpty();
    }

    [Fact]
    public void Tek_hanesi_farkli_tek_aday_onerilir()
    {
        var o = A("043301078");
        var l = A("243301078");

        EslestirmeKurali.Oneriler([o, A("BOS-01")], [l, A("233301056")]).Should().Equal(new EslesmeCifti(o.Id, l.Id));
    }

    [Fact]
    public void Birden_fazla_aday_varsa_bastaki_hanesi_farkli_olan_tercih_edilir()
    {
        var o = A("043301078");
        var bastaki = A("243301078");
        var sondaki = A("043301079");

        EslestirmeKurali.Oneriler([o], [bastaki, sondaki]).Should().Equal(new EslesmeCifti(o.Id, bastaki.Id));
    }

    [Fact]
    public void Tek_aday_kalmiyorsa_oneri_yapilmaz()
    {
        var o = A("043301078");

        EslestirmeKurali.Oneriler([o], [A("043301079"), A("043301077")]).Should().BeEmpty();
        EslestirmeKurali.Oneriler([o], [A("143301078"), A("243301078")]).Should().BeEmpty();
    }

    [Fact]
    public void Oneri_iki_yonde_de_tek_olmali()
    {
        var l = A("243301078");

        EslestirmeKurali.Oneriler([A("043301078"), A("143301078")], [l]).Should().BeEmpty();
    }
}

public class AdOnerisiTestleri
{
    private static EslestirmeAdayi A(string ad, string no = "BOS-01") => new(Guid.NewGuid(), no, ad);

    [Theory]
    [InlineData("ÖZLEM YAVUZ", "Özlem Yavuz")]
    [InlineData("OZLEM YAVUZ", "Özlem YAVUZ")]
    [InlineData("ılgın  çelik", "ILGIN ÇELİK")]
    [InlineData("MUSTAFA KEMAL YILDIRIMO", "Mustafa Kemal Yıldırımoğlu")]
    [InlineData("SERIFE CAKR", "Şerife Çakır")]
    public void Turkce_harf_buyuk_kucuk_harf_kesilme_ve_tek_harf_hatasi_guclu_benzerliktir(string optikteki, string listedeki)
    {
        Sds.Domain.Ogrenciler.AdSoyadKurali.GucluBenzerMi(optikteki, listedeki).Should().BeTrue();
    }

    [Theory]
    [InlineData("AHMET YILMAZ", "Ayşe Yılmaz")]
    [InlineData("ALİ", "Ali Kaya")]
    [InlineData("ALI KAYA", "Ali Kara Can")]
    [InlineData("ECE AK", "Ece Ok")]
    [InlineData("", "Ali Kaya")]
    [InlineData("ALİ KAYA", "")]
    public void Farkli_ya_da_kisa_ve_belirsiz_adlar_guclu_benzer_degildir(string optikteki, string listedeki)
    {
        Sds.Domain.Ogrenciler.AdSoyadKurali.GucluBenzerMi(optikteki, listedeki).Should().BeFalse();
    }

    [Fact]
    public void Tek_guclu_aday_varsa_onerilir()
    {
        var o = A("ÖZLEM YAVUZ");
        var l = A("Özlem Yavuz", "233301044");

        EslestirmeKurali.AdOnerileri([o, A("DİLEK CAN", "BOS-02")], [l, A("Oğuz Gül", "233301056")])
            .Should().Equal(new EslesmeCifti(o.Id, l.Id));
    }

    [Fact]
    public void Listede_ayni_adli_iki_ogrenci_varsa_oneri_yapilmaz()
    {
        EslestirmeKurali.AdOnerileri([A("ALİ KAYA")], [A("Ali Kaya", "233301001"), A("Ali Kaya", "233301002")]).Should().BeEmpty();
    }

    [Fact]
    public void Ayni_ogrenciye_iki_optik_kaydi_benziyorsa_oneri_yapilmaz()
    {
        EslestirmeKurali.AdOnerileri([A("ALİ KAYA"), A("ALI KAYA", "BOS-02")], [A("Ali Kaya", "233301001")]).Should().BeEmpty();
    }

    private static EslestirmeAdayi N(string no) => new(Guid.NewGuid(), no);

    [Fact]
    public void Okunamayan_haneli_numara_tek_adayla_tutuyorsa_onerilir()
    {
        var optik = N("2433120 5");
        var liste = N("243312045");

        var ciftler = EslestirmeKurali.OkunamayanHaneOnerileri([optik, N("233301014")], [liste, N("253301016"), N("253311045")]);

        ciftler.Should().Equal(new EslesmeCifti(optik.Id, liste.Id));
    }

    [Fact]
    public void Okunamayan_haneli_numara_birden_fazla_numarayla_tutuyorsa_onerilmez()
    {
        var ciftler = EslestirmeKurali.OkunamayanHaneOnerileri([N("2433120 5")], [N("243312045"), N("243312005")]);

        ciftler.Should().BeEmpty();
    }

    [Fact]
    public void Ayni_liste_numarasina_iki_okunamayan_haneli_kayit_tutuyorsa_onerilmez()
    {
        var ciftler = EslestirmeKurali.OkunamayanHaneOnerileri([N("2433120 5"), N("24331 045")], [N("243312045")]);

        ciftler.Should().BeEmpty();
    }

    [Fact]
    public void Sondaki_hanesi_okunamayan_numara_da_onerilir()
    {
        var optik = N("24331204 ");
        var liste = N("243312045");

        EslestirmeKurali.OkunamayanHaneOnerileri([optik], [liste, N("243312146")]).Should().Equal(new EslesmeCifti(optik.Id, liste.Id));
    }
}
