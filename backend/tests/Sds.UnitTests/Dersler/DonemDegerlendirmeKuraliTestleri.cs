using FluentAssertions;
using Sds.Domain.Dersler;

namespace Sds.UnitTests.Dersler;

public class DonemDegerlendirmeKuraliTestleri
{
    [Theory]
    [InlineData(new[] { SinavTuru.Vize, SinavTuru.Final })]
    [InlineData(new[] { SinavTuru.Vize, SinavTuru.Butunleme })]
    [InlineData(new[] { SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme })]
    public void Vize_ve_final_ya_da_butunleme_girildiyse_acilir(SinavTuru[] girilenler)
    {
        DonemDegerlendirmeKurali.AcilabilirMi(girilenler).Should().BeTrue();
    }

    [Theory]
    [InlineData(new SinavTuru[0])]
    [InlineData(new[] { SinavTuru.Vize })]
    [InlineData(new[] { SinavTuru.Final })]
    [InlineData(new[] { SinavTuru.Final, SinavTuru.Butunleme })]
    public void Vize_yoksa_ya_da_tek_sinav_varsa_acilmaz(SinavTuru[] girilenler)
    {
        DonemDegerlendirmeKurali.AcilabilirMi(girilenler).Should().BeFalse();
    }

    [Fact]
    public void Kapaliyken_kullaniciya_gosterilecek_aciklama_vardir()
    {
        DonemDegerlendirmeKurali.KapaliAciklamasi.Should().Contain("Vize + Final").And.Contain("Vize + Bütünleme");
    }
}
