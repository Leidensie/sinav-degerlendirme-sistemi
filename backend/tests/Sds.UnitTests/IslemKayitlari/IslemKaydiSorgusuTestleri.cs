using FluentAssertions;
using Sds.Application.IslemKayitlari;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.UnitTests.IslemKayitlari;

/// <summary>GEREKSINIMLER-v2 §3 görünürlük: Dekanlık tümü, bölüm başkanı kendi bölümü, öğretim elemanı kendi + yardımcıları.</summary>
public class IslemKaydiSorgusuTestleri
{
    private static readonly Guid Bolum = Guid.NewGuid();
    private static readonly IslemKaydiSuzgeci Bos = new(null, null, null, null, null);

    private static IsteyenKullanici Kim(Rol roller, Guid? bolum = null) => new(Guid.NewGuid(), roller, bolum);

    [Theory]
    [InlineData(Rol.OgretimElemani, IslemKapsami.Fakulte)]
    [InlineData(Rol.BolumBaskani | Rol.OgretimElemani, IslemKapsami.Fakulte)]
    [InlineData(Rol.OgretimElemani, IslemKapsami.Bolum)]
    [InlineData(Rol.Yardimci, IslemKapsami.Bolum)]
    [InlineData(Rol.Dekanlik, IslemKapsami.Kendi)]
    public void Rolun_yetmedigi_kapsam_reddedilir(Rol roller, IslemKapsami kapsam)
    {
        var sorgu = () => IslemKaydiServisi.Sorgu(Kim(roller, Bolum), kapsam, Bos, 10);
        sorgu.Should().Throw<YetkisizHatasi>();
    }

    [Fact]
    public void Bolum_kapsami_tokendaki_bolumle_sinirlanir()
    {
        var s = IslemKaydiServisi.Sorgu(Kim(Rol.BolumBaskani, Bolum), IslemKapsami.Bolum, Bos, 10);

        s.KapsamBolumId.Should().Be(Bolum);
        s.KapsamKullaniciId.Should().BeNull();
    }

    [Fact]
    public void Ogretim_elemani_yardimcilarini_gorur_yardimci_yalniz_kendini()
    {
        var hoca = Kim(Rol.OgretimElemani);
        var yardimci = Kim(Rol.Yardimci);

        var h = IslemKaydiServisi.Sorgu(hoca, IslemKapsami.Kendi, Bos, 10);
        var y = IslemKaydiServisi.Sorgu(yardimci, IslemKapsami.Kendi, Bos, 10);

        h.KapsamKullaniciId.Should().Be(hoca.Id);
        h.YardimcilariDahil.Should().BeTrue();
        y.KapsamKullaniciId.Should().Be(yardimci.Id);
        y.YardimcilariDahil.Should().BeFalse();
    }

    [Fact]
    public void Tarih_araligi_turkiye_saatiyle_gun_sonu_dahil()
    {
        var s = IslemKaydiServisi.Sorgu(Kim(Rol.Dekanlik), IslemKapsami.Fakulte, Bos with { Baslangic = new(2026, 12, 1), Bitis = new(2026, 12, 1) }, 10);

        s.Baslangic.Should().Be(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.FromHours(3)));
        s.Bitis.Should().Be(new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.FromHours(3)));
        var ters = () => IslemKaydiServisi.Sorgu(Kim(Rol.Dekanlik), IslemKapsami.Fakulte, Bos with { Baslangic = new(2026, 12, 2), Bitis = new(2026, 12, 1) }, 10);
        ters.Should().Throw<IsKuraliHatasi>();
    }
}
