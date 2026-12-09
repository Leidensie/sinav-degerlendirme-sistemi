using FluentAssertions;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.YapayZeka;
using Sds.Domain.Dersler;

namespace Sds.UnitTests.YapayZeka;

public class BosYapayZekaServisiTestleri
{
    private readonly BosYapayZekaServisi _servis = new();

    [Fact]
    public void Yapilandirilmamis_gorunur()
    {
        _servis.Yapilandirildi.Should().BeFalse();
        _servis.Durum.Should().Be(new YapayZekaDurumu(false, "Yapay zeka servisi henüz yapılandırılmadı."));
    }

    [Fact]
    public async Task Sinav_yorumu_uretmez_yapilandirilmadi_mesaji_doner()
    {
        var istek = new SinavYorumuIstegi("BIL301", "Veri Yapıları", SinavTuru.Vize, 30, 62.5m, 70, [new CiktiOzeti("Problemi modeller", 55)]);

        var yorum = await _servis.SinavYorumuUretAsync(istek);

        yorum.Should().Be(new SinavYorumu(false, "Yapay zeka servisi henüz yapılandırılmadı."));
    }

    [Fact]
    public async Task Yapilandirilmamis_servis_cikti_onermez()
    {
        var katalog = new List<KaynakCiktisi> { new(Guid.NewGuid(), "Problem çözer", ["2026-2027 Güz · Vize"]) };

        (await _servis.BenzerCiktilariOnerAsync("problem cozer", katalog)).Should().BeEmpty();
    }
}
