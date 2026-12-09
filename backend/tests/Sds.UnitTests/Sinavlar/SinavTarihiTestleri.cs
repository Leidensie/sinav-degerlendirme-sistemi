using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.UnitTests.Sinavlar;

/// <summary>İsteğe bağlı sınav tarihi: sihirbazın 1. adımında girilir, sınav tamamlandıktan sonra da düzenlenebilir.</summary>
public class SinavTarihiTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 11, 20, 9, 0, 0, TimeSpan.Zero);

    private static Sinav YeniSinav(SinavFormati format = SinavFormati.CoktanSecmeli) =>
        new(Guid.NewGuid(), SinavTuru.Vize, format, Guid.NewGuid(), Zaman);

    [Fact]
    public void Yeni_sinavda_tarih_bostur()
    {
        YeniSinav().SinavTarihi.Should().BeNull();
    }

    [Theory]
    [InlineData(SinavFormati.CoktanSecmeli)]
    [InlineData(SinavFormati.AcikUclu)]
    public void Tarih_girilir_degistirilir_ve_temizlenir(SinavFormati format)
    {
        var s = YeniSinav(format);

        s.SinavTarihiBelirle(new DateOnly(2026, 11, 14), Zaman.AddHours(1));
        s.SinavTarihi.Should().Be(new DateOnly(2026, 11, 14));
        s.GuncellemeTarihi.Should().Be(Zaman.AddHours(1));

        s.SinavTarihiBelirle(new DateOnly(2026, 11, 15), Zaman);
        s.SinavTarihi.Should().Be(new DateOnly(2026, 11, 15));

        s.SinavTarihiBelirle(null, Zaman);
        s.SinavTarihi.Should().BeNull();
    }

    [Fact]
    public void Tarih_sihirbazin_adimlarini_etkilemez()
    {
        var s = YeniSinav();
        s.SinavTarihiBelirle(new DateOnly(2026, 11, 14), Zaman);

        s.TamamlananAdim.Should().Be(0);
        s.Durum.Should().Be(SinavDurumu.Taslak);
    }

    [Theory]
    [InlineData(1999, 12, 31)]
    [InlineData(2100, 1, 1)]
    [InlineData(1, 1, 1)]
    public void Akla_yatkin_olmayan_tarih_reddedilir(int yil, int ay, int gun)
    {
        var s = YeniSinav();
        var islem = () => s.SinavTarihiBelirle(new DateOnly(yil, ay, gun), Zaman);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("Sınav tarihi geçersiz*");
        s.SinavTarihi.Should().BeNull();
    }

    [Theory]
    [InlineData(2000, 1, 1)]
    [InlineData(2099, 12, 31)]
    public void Sinir_tarihler_kabul_edilir(int yil, int ay, int gun)
    {
        var s = YeniSinav();
        s.SinavTarihiBelirle(new DateOnly(yil, ay, gun), Zaman);
        s.SinavTarihi.Should().Be(new DateOnly(yil, ay, gun));
    }
}
