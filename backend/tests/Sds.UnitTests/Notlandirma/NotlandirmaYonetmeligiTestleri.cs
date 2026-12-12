using System.Text.Json;
using FluentAssertions;
using Sds.Application.Ayarlar;
using Sds.Domain.Notlandirma;

namespace Sds.UnitTests.Notlandirma;

public class NotlandirmaYonetmeligiTestleri
{
    [Fact]
    public void Varsayilan_yonetmelik_gecerlidir_ve_dokumandaki_degerleri_tasir()
    {
        var y = NotlandirmaYonetmeligi.Varsayilan;

        y.Dogrula().Should().BeEmpty();
        y.VizeAgirligi.Should().Be(40);
        y.FinalAgirligi.Should().Be(60);
        y.GecmeEsigi.Should().Be(60);
        y.SartliHarfler.Should().Equal("DC");
        y.HarfSemasi.Araliklar.Select(a => (a.Harf, a.AltSinir)).Should().Equal(
            ("AA", 90m), ("BA", 85m), ("BB", 80m), ("CB", 70m), ("CC", 60m), ("DC", 50m), ("FF", 0m));
    }

    [Fact]
    public void Agirliklar_toplami_100_olmalidir()
    {
        (NotlandirmaYonetmeligi.Varsayilan with { VizeAgirligi = 50 }).Dogrula()
            .Should().ContainSingle().Which.Should().Contain("toplamı %100");
    }

    [Fact]
    public void Sartli_harf_semada_olmalidir()
    {
        (NotlandirmaYonetmeligi.Varsayilan with { SartliHarfler = ["DD"] }).Dogrula()
            .Should().ContainSingle().Which.Should().Contain("DD");
    }

    [Fact]
    public void Sema_azalan_sirada_olmali_ve_en_dusuk_harf_0dan_baslamali()
    {
        new HarfNotuSemasi("X", 1, [new("AA", 90), new("BA", 95), new("FF", 0)]).Dogrula().Should().Contain(h => h.Contains("azalan"));
        new HarfNotuSemasi("X", 1, [new("AA", 90), new("FF", 10)]).Dogrula().Should().Contain(h => h.Contains("0"));
        new HarfNotuSemasi("X", 1, [new("AA", 90), new("AA", 0)]).Dogrula().Should().Contain(h => h.Contains("iki kez"));
        new HarfNotuSemasi("X", 1, [new("AA", 0)]).Dogrula().Should().Contain(h => h.Contains("en az iki"));
    }

    [Fact]
    public void Kayit_esitligi_icerige_goredir()
    {
        var kopya = NotlandirmaYonetmeligi.Varsayilan with
        {
            HarfSemasi = HarfNotuSemasi.Varsayilan with { Araliklar = HarfNotuSemasi.Varsayilan.Araliklar.ToList() },
            SartliHarfler = ["DC"],
        };

        kopya.AyniMi(NotlandirmaYonetmeligi.Varsayilan).Should().BeTrue();
        (kopya with { GecmeEsigi = 65 }).AyniMi(NotlandirmaYonetmeligi.Varsayilan).Should().BeFalse();
    }

    /// <summary>GEREKSINIMLER-v2 §5: eski ayar ve dönem snapshot'larındaki ganoEsigi alanı okunurken yok sayılır.</summary>
    [Fact]
    public void Eski_kayittaki_gano_esigi_okunurken_yok_sayilir()
    {
        var json = JsonSerializer.Serialize(NotlandirmaYonetmeligi.Varsayilan, SistemAyarlari.Json).TrimEnd('}') + ",\"ganoEsigi\":2.5}";

        var y = JsonSerializer.Deserialize<NotlandirmaYonetmeligi>(json, SistemAyarlari.Json)!;

        y.AyniMi(NotlandirmaYonetmeligi.Varsayilan).Should().BeTrue();
    }
}
