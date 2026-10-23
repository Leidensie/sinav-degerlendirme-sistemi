using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;

namespace Sds.UnitTests.Dersler;

public class AkademikTakvimTestleri
{
    [Theory]
    [InlineData("2026-2027", 2026)]
    [InlineData(" 1999-2000 ", 1999)]
    public void Gecerli_akademik_yil_ayristirilir(string metin, int baslangic)
    {
        var yil = AkademikYil.Ayristir(metin);

        yil.BaslangicYili.Should().Be(baslangic);
        yil.ToString().Should().Be($"{baslangic}-{baslangic + 1}");
    }

    [Theory]
    [InlineData("")]
    [InlineData("2026")]
    [InlineData("2026-2028")]
    [InlineData("2027-2026")]
    [InlineData("2026/2027")]
    [InlineData("26-27")]
    [InlineData("1899-1900")]
    public void Gecersiz_akademik_yil_reddedilir(string metin)
    {
        AkademikYil.GecerliMi(metin).Should().BeFalse();
        var islem = () => AkademikYil.Ayristir(metin);
        islem.Should().Throw<IsKuraliHatasi>().WithMessage("*2026-2027*");
    }

    [Fact]
    public void Akademik_yillar_baslangic_yilina_gore_karsilastirilir_ve_onceki_hesaplanir()
    {
        var yil = AkademikYil.Ayristir("2026-2027");

        yil.Onceki().ToString().Should().Be("2025-2026");
        yil.Should().Be(new AkademikYil(2026));
        yil.CompareTo(new AkademikYil(2025)).Should().BePositive();
    }

    [Theory]
    [InlineData(2026, 9, 1, "2026-2027", Donem.Guz)]
    [InlineData(2026, 12, 31, "2026-2027", Donem.Guz)]
    [InlineData(2027, 1, 31, "2026-2027", Donem.Guz)]
    [InlineData(2027, 2, 1, "2026-2027", Donem.Bahar)]
    [InlineData(2027, 8, 31, "2026-2027", Donem.Bahar)]
    [InlineData(2026, 10, 23, "2026-2027", Donem.Guz)]
    public void Guncel_yil_ve_donem_tarihten_hesaplanir(int y, int a, int g, string beklenenYil, Donem beklenenDonem)
    {
        var (yil, donem) = AkademikTakvimKurali.Varsayilan.Guncel(new DateOnly(y, a, g));

        yil.ToString().Should().Be(beklenenYil);
        donem.Should().Be(beklenenDonem);
    }

    [Fact]
    public void Yil_secenekleri_guncel_yil_ve_onceki_yillari_ve_kayitli_yillari_yeniden_eskiye_icerir()
    {
        var kurallar = AkademikTakvimKurali.Varsayilan;
        var guncel = new AkademikYil(2026);

        var secenekler = kurallar.YilSecenekleri(guncel, [new AkademikYil(2015), new AkademikYil(2025), new AkademikYil(2027)]);

        secenekler.Select(s => s.ToString()).Should().Equal(
            "2027-2028", "2026-2027", "2025-2026", "2024-2025", "2023-2024", "2022-2023", "2015-2016");
    }

    [Fact]
    public void Akademik_donem_yil_ve_donemle_olusur()
    {
        var d = new AkademikDonem(AkademikYil.Ayristir("2026-2027"), Donem.Bahar);

        d.Yil.Should().Be("2026-2027");
        d.Donem.Should().Be(Donem.Bahar);
        d.Id.Should().NotBeEmpty();
    }
}
