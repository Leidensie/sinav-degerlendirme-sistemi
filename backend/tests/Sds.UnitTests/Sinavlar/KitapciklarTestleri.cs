using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

public class KitapciklarTestleri
{
    [Fact]
    public void Kitapcik_sayisi_harflere_cevrilir_en_fazla_dorttur()
    {
        Kitapciklar.Harfler(1).Should().Equal("A");
        Kitapciklar.Harfler(4).Should().Equal("A", "B", "C", "D");
        FluentActions.Invoking(() => Kitapciklar.Harfler(5)).Should().Throw<IsKuraliHatasi>();
        FluentActions.Invoking(() => Kitapciklar.Harfler(0)).Should().Throw<IsKuraliHatasi>();
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("B", null)]
    [InlineData("C", "B")]
    public void Tek_kitapcikli_sinavda_her_kayit_A_sayilir(string? optikteki, string? secilen)
    {
        Kitapciklar.Etkin(optikteki, secilen, 1).Should().Be("A");
    }

    [Theory]
    [InlineData("B", null, "B")]
    [InlineData("A", null, "A")]
    [InlineData(null, null, null)]
    [InlineData("C", null, null)]
    [InlineData("C", "B", "B")]
    [InlineData(null, "A", "A")]
    [InlineData("A", "B", "B")]
    public void Birden_fazla_kitapcikta_secilen_yoksa_optikteki_tanimliysa_kullanilir(string? optikteki, string? secilen, string? beklenen)
    {
        Kitapciklar.Etkin(optikteki, secilen, 2).Should().Be(beklenen);
    }
}
