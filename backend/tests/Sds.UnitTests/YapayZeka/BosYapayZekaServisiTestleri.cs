using FluentAssertions;
using Sds.Application.YapayZeka;

namespace Sds.UnitTests.YapayZeka;

public class BosYapayZekaServisiTestleri
{
    private readonly BosYapayZekaServisi _servis = new();

    [Fact]
    public void Yapilandirilmamis_gorunur()
    {
        _servis.Durum.Yapilandirildi.Should().BeFalse();
        _servis.Durum.Model.Should().BeNull();
        _servis.Durum.Mesaj.Should().Contain("YapayZeka__ApiKey");
    }

    [Fact]
    public async Task Her_cagri_acik_mesajla_reddedilir()
    {
        var ayristir = () => _servis.KitapcikAyristirAsync(new KitapcikBelgesi("a.pdf", "application/pdf", [1]));
        var degerlendir = () => _servis.DegerlendirmeUretAsync(new DegerlendirmeVerisi("BIL301", "Ad", "Vize", "Çoktan Seçmeli", 1, 50, 50, 60, [], []));

        await ayristir.Should().ThrowAsync<YapayZekaHatasi>().WithMessage("*elle tamamlayabilirsiniz*");
        await degerlendir.Should().ThrowAsync<YapayZekaHatasi>();
    }
}
