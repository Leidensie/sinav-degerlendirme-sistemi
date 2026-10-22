using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.Kullanicilar;

public class SifreKuraliTestleri
{
    [Theory]
    [InlineData("ali@selcuk.edu.tr", "12345", "ali12345*")]
    [InlineData("  Ali.Veli@Selcuk.edu.tr ", " 007 ", "ali.veli007*")]
    public void Sifirlama_sifresi_eposta_oneki_personel_no_ve_yildizdan_olusur(string eposta, string personelNo, string beklenen)
    {
        SifreKurali.SifirlamaSifresi(eposta, personelNo).Should().Be(beklenen);
    }

    [Theory]
    [InlineData("")]
    [InlineData("selcuk.edu.tr")]
    [InlineData("@selcuk.edu.tr")]
    [InlineData("ali@")]
    [InlineData("a@b@c")]
    public void Gecersiz_eposta_is_kurali_hatasi_verir(string eposta)
    {
        var islem = () => EpostaKurali.Normallestir(eposta);
        islem.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Gecerli_sifre_hata_dondurmez()
    {
        SifreKurali.Dogrula("guvenli123").Should().BeEmpty();
    }

    [Theory]
    [InlineData("kisa1")]
    [InlineData("sadeceharf")]
    [InlineData("12345678")]
    [InlineData("")]
    public void Kurala_uymayan_sifre_hata_dondurur(string sifre)
    {
        SifreKurali.Dogrula(sifre).Should().NotBeEmpty();
    }

    [Fact]
    public void Sifirlama_sifresi_kendisi_de_sifre_kuralina_uyar()
    {
        SifreKurali.Dogrula(SifreKurali.SifirlamaSifresi("ali@selcuk.edu.tr", "12345")).Should().BeEmpty();
    }
}
