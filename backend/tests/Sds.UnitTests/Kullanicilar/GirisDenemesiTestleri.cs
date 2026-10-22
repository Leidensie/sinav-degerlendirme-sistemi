using FluentAssertions;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.Kullanicilar;

public class GirisDenemesiTestleri
{
    private static readonly DateTimeOffset T0 = new(2026, 10, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly GirisKilidiKurali Kural = new(MaksHataliDeneme: 5, KilitSuresi: TimeSpan.FromMinutes(5));

    private static GirisDenemesi Hatali(int adet)
    {
        var d = new GirisDenemesi("ali@selcuk.edu.tr");
        for (var i = 0; i < adet; i++)
        {
            d.HataliDenemeKaydet(T0.AddSeconds(i), Kural);
        }

        return d;
    }

    [Fact]
    public void Dort_hatali_denemede_kilitlenmez_ve_kalan_hak_birdir()
    {
        var d = Hatali(4);

        d.KilitliMi(T0.AddSeconds(4)).Should().BeFalse();
        d.KalanHak(Kural).Should().Be(1);
    }

    [Fact]
    public void Besinci_hatali_denemede_bes_dakika_kilitlenir()
    {
        var d = Hatali(5);
        var besinci = T0.AddSeconds(4);

        d.KilitBitis.Should().Be(besinci.AddMinutes(5));
        d.KilitliMi(besinci.AddMinutes(5).AddSeconds(-1)).Should().BeTrue();
        d.KalanKilitSuresi(besinci.AddMinutes(2)).Should().Be(TimeSpan.FromMinutes(3));
    }

    [Fact]
    public void Kilit_suresi_dolunca_kilit_kalkar_ve_haklar_yenilenir()
    {
        var d = Hatali(5);
        var sonra = T0.AddMinutes(10);

        d.KilitliMi(sonra).Should().BeFalse();

        d.HataliDenemeKaydet(sonra, Kural);
        d.KilitliMi(sonra).Should().BeFalse();
        d.KalanHak(Kural).Should().Be(4);
    }

    [Fact]
    public void Kilitliyken_kaydedilen_deneme_kilidi_uzatmaz()
    {
        var d = Hatali(5);
        var bitis = d.KilitBitis;

        d.HataliDenemeKaydet(T0.AddMinutes(1), Kural);

        d.KilitBitis.Should().Be(bitis);
    }
}
