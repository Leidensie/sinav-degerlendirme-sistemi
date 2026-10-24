using FluentAssertions;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.YapayZeka;

namespace Sds.UnitTests.YapayZeka;

public class BosYapayZekaServisiTestleri
{
    [Fact]
    public async Task Yapilandirilmamis_servis_cikti_onermez()
    {
        var servis = new BosYapayZekaServisi();
        var katalog = new List<KaynakCiktisi> { new(Guid.NewGuid(), "Problem çözer", ["2026-2027 Güz · Vize"]) };

        servis.Yapilandirildi.Should().BeFalse();
        (await servis.BenzerCiktilariOnerAsync("problem cozer", katalog)).Should().BeEmpty();
    }
}
