using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.Kullanicilar;

public class SifreKuraliTestleri
{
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
    public void Gecici_sifre_kurala_uyar_ve_her_seferinde_farklidir()
    {
        var rastgele = new Random(42);
        var sifreler = Enumerable.Range(0, 200).Select(_ => GeciciSifreKurali.Uret(rastgele.Next)).ToList();

        sifreler.Should().OnlyContain(s => s.Length == GeciciSifreKurali.Uzunluk && GeciciSifreKurali.GecerliMi(s));
        sifreler.Should().OnlyContain(s => SifreKurali.Dogrula(s).Count == 0, "kullanıcının kendi şifresi kuralına da uyar");
        sifreler.Should().OnlyHaveUniqueItems();
        sifreler.SelectMany(s => s).Should().NotContain(['0', 'O', '1', 'l', 'I'], "karışabilecek karakterler kullanılmaz");
    }

    [Fact]
    public void Gecici_sifre_her_turden_karakter_icerir_rastgele_kaynak_hep_sifir_donse_bile()
    {
        var sifre = GeciciSifreKurali.Uret(_ => 0);

        GeciciSifreKurali.GecerliMi(sifre).Should().BeTrue();
    }

    [Theory]
    [InlineData("Kisa1!")]
    [InlineData("hepsikucukharf1!")]
    [InlineData("HEPSIBUYUKHARF1!")]
    [InlineData("SembolYokSifre12")]
    [InlineData("RakamYok.Sifre!")]
    public void Kurala_uymayan_gecici_sifre_gecersiz(string sifre) => GeciciSifreKurali.GecerliMi(sifre).Should().BeFalse();
}
