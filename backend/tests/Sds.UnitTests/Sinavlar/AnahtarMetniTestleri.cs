using FluentAssertions;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

public class AnahtarMetniTestleri
{
    [Fact]
    public void Duz_metin_soru_soru_ayristirilir_kucuk_harf_ve_bosluk_sorun_olmaz()
    {
        var sonuc = AnahtarMetni.Ayristir("ab cDe", cokluDogru: false);

        sonuc.Gecerli.Should().BeTrue();
        sonuc.Cevaplar.Should().Equal("A", "B", "C", "D", "E");
    }

    [Fact]
    public void Koseli_parantez_coklu_dogrudur_tire_girilmemis_sorudur()
    {
        var sonuc = AnahtarMetni.Ayristir("AB[DC]-E[ABCDE]", cokluDogru: true);

        sonuc.Gecerli.Should().BeTrue();
        sonuc.Cevaplar.Should().Equal("A", "B", "CD", "", "E", "ABCDE");
    }

    [Fact]
    public void Coklu_dogru_kapaliyken_birden_fazla_sik_hatadir_tek_sikli_parantez_kabul_edilir()
    {
        var sonuc = AnahtarMetni.Ayristir("A[CD][B]", cokluDogru: false);

        sonuc.Hatalar.Should().ContainSingle().Which.Should().StartWith("2. soru: birden fazla doğru şık");
        sonuc.Cevaplar.Should().Equal("A", "CD", "B");
    }

    [Theory]
    [InlineData("ABX", "3. karakter ('X') geçersiz")]
    [InlineData("A[BC", "2. karakterde açılan köşeli parantez kapatılmamış")]
    [InlineData("A[]B", "2. soru: köşeli parantezin içi boş")]
    [InlineData("A]B", "2. karakterde açılmamış")]
    [InlineData("A[B1]", "2. soru: köşeli parantez içinde geçersiz karakter ('1')")]
    public void Bozuk_metin_konumuyla_birlikte_hata_verir(string metin, string hata)
    {
        AnahtarMetni.Ayristir(metin, cokluDogru: true).Hatalar.Should().ContainSingle().Which.Should().StartWith(hata);
    }

    [Fact]
    public void Yazim_ayristirmanin_tersidir()
    {
        string[] cevaplar = ["A", "CD", "", "E"];

        var metin = AnahtarMetni.Yaz(cevaplar);

        metin.Should().Be("A[CD]-E");
        AnahtarMetni.Ayristir(metin, cokluDogru: true).Cevaplar.Should().Equal(cevaplar);
    }

    [Fact]
    public void Uzunluk_tutmuyorsa_uyari_verilir()
    {
        AnahtarMetni.UzunlukUyarisi(24, 25).Should().Be("Metinde 24 soru var, soru sayısı 25.");
        AnahtarMetni.UzunlukUyarisi(25, 25).Should().BeNull();
    }

    [Fact]
    public void Optik_satirinin_cevaplari_anahtara_cevrilir_bos_cevap_girilmemis_olur()
    {
        AnahtarMetni.OptiktenAl("AB-E").Should().Equal("A", "B", "", "E");
    }
}
