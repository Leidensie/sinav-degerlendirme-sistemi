using FluentAssertions;
using Sds.Domain.Eslestirme;

namespace Sds.UnitTests.Eslestirme;

public class BenzerNumaraKuraliTestleri
{
    [Theory]
    [InlineData("003311079", "203311079", 0)]
    [InlineData("233301014", "233301015", 8)]
    [InlineData("233301014", "233381014", 4)]
    public void Ayni_uzunlukta_tek_hanesi_farkli_numaralar_benzerdir(string a, string b, int hane)
    {
        BenzerNumaraKurali.FarkliHane(a, b).Should().Be(hane);
        BenzerNumaraKurali.BenzerMi(b, a).Should().BeTrue();
    }

    [Theory]
    [InlineData("233301014", "233301014")]
    [InlineData("233301014", "233301041")]
    [InlineData("23330101", "233301014")]
    [InlineData("BOS-01", "BOS-02")]
    [InlineData("23330101X", "233301014")]
    [InlineData("", "")]
    public void Ayni_iki_haneden_fazla_farkli_ya_da_rakam_disi_numaralar_benzer_degildir(string a, string b)
    {
        BenzerNumaraKurali.BenzerMi(a, b).Should().BeFalse();
    }

    [Theory]
    [InlineData("2433120 5", "243312045", 7)]
    [InlineData("2433120 5", "243312005", 7)]
    [InlineData("*43312045", "243312045", 0)]
    [InlineData("24 3120 5", "243312045", 2)]
    [InlineData("24331204 ", "243312045", 8)]
    [InlineData(" 43312045", "243312045", 0)]
    public void Okunamayan_hane_joker_sayilir_okunan_haneler_ayni_olmali(string optik, string liste, int ilkOkunamayan)
    {
        BenzerNumaraKurali.JokerHane(optik, liste).Should().Be(ilkOkunamayan);
    }

    [Theory]
    [InlineData("2433120 5", "243312046")]
    [InlineData("2433120 5", "24331204")]
    [InlineData("243312045", "243312045")]
    [InlineData("2433120 5", "2433120 5")]
    [InlineData("         ", "243312045")]
    public void Okunan_hanesi_farkli_ya_da_okunamayan_hanesi_olmayan_numara_jokerle_tutmaz(string optik, string liste)
    {
        BenzerNumaraKurali.JokerHane(optik, liste).Should().BeNull();
    }
}
