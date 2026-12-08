using FluentAssertions;
using Sds.Domain.Ogrenciler;

namespace Sds.UnitTests.Ogrenciler;

public class OgrenciNoKuraliTestleri
{
    [Theory]
    [InlineData("")]
    [InlineData("         ")]
    [InlineData("*********")]
    [InlineData(" * -  ")]
    public void Bos_ya_da_okunamayan_numara_bos_sayilir(string ham)
    {
        OgrenciNoKurali.BosMu(ham).Should().BeTrue();
    }

    [Theory]
    [InlineData("233301014")]
    [InlineData("000000000")]
    [InlineData("2333*1014")]
    public void Herhangi_bir_hanesi_okunan_numara_bos_degildir(string ham)
    {
        OgrenciNoKurali.BosMu(ham).Should().BeFalse();
    }

    [Theory]
    [InlineData(" 233301014 ", "233301014")]
    [InlineData("003311079", "003311079")]
    public void Normallestirme_bosluklari_atar_bastaki_sifirlari_korur(string ham, string beklenen)
    {
        OgrenciNoKurali.Normallestir(ham).Should().Be(beklenen);
    }

    [Theory]
    [InlineData("233301014", true)]
    [InlineData("003311079", true)]
    [InlineData("2333*1014", false)]
    [InlineData("23330 014", false)]
    [InlineData("", false)]
    public void Gecerli_numara_yalnizca_rakamdan_olusur(string no, bool beklenen)
    {
        OgrenciNoKurali.GecerliMi(no).Should().Be(beklenen);
    }

    [Fact]
    public void Gecici_numara_sirali_uretilir_ve_taninir()
    {
        var no = OgrenciNoKurali.GeciciNumara(2);

        no.Should().Be("BOS-02");
        OgrenciNoKurali.GeciciMi(no).Should().BeTrue();
        OgrenciNoKurali.GeciciMi("233301014").Should().BeFalse();
        OgrenciNoKurali.GecerliMi(no).Should().BeFalse();
    }

    [Theory]
    [InlineData("  AHMET   YILMAZ ", "AHMET YILMAZ")]
    [InlineData("Ayşe\tÇelik", "Ayşe Çelik")]
    [InlineData("   ", "")]
    public void Ad_soyad_bosluklari_sadelestirilir(string ham, string beklenen)
    {
        AdSoyadKurali.Normallestir(ham).Should().Be(beklenen);
    }

    [Fact]
    public void Ad_ve_soyad_birlestirilir()
    {
        AdSoyadKurali.Birlestir(" Ayşe ", "ÇELİK ").Should().Be("Ayşe ÇELİK");
        AdSoyadKurali.Birlestir("Ayşe", null).Should().Be("Ayşe");
    }

    [Theory]
    [InlineData("Ahmet Yılmaz", "AHMET YILMAZ", true)]
    [InlineData("  ayşe   ılgın ", "AYŞE ILGIN", true)]
    [InlineData("İrem Işık", "irem ışık", true)]
    [InlineData("Ahmet Yılmaz", "Ahmet Yilmaz", false)]
    [InlineData("Ahmet Yılmaz", "Mehmet Yılmaz", false)]
    [InlineData("", "", true)]
    public void Ad_soyad_bosluk_ve_turkce_buyuk_kucuk_harf_farki_gozetilmeden_karsilastirilir(string a, string b, bool beklenen)
    {
        AdSoyadKurali.AyniMi(a, b).Should().Be(beklenen);
    }

    [Theory]
    [InlineData("000000000", true)]
    [InlineData("0", true)]
    [InlineData("003301090", false)]
    [InlineData("", false)]
    [InlineData("BOS-01", false)]
    public void Tamami_sifir_numara_cevap_anahtari_numarasidir(string no, bool beklenen)
    {
        OgrenciNoKurali.AnahtarNumarasiMi(no).Should().Be(beklenen);
    }

    [Theory]
    [InlineData("2433120 5", true)]
    [InlineData("24331204*", true)]
    [InlineData("-43312045", true)]
    [InlineData("243312045", false)]
    [InlineData("         ", false)]
    [InlineData("24331X0 5", false)]
    [InlineData("BOS-01", false)]
    public void Okunamayan_haneli_numara_rakam_ve_okunamayan_hane_isaretinden_olusur(string no, bool beklenen)
    {
        OgrenciNoKurali.OkunamayanHaneliMi(no).Should().Be(beklenen);
    }
}
