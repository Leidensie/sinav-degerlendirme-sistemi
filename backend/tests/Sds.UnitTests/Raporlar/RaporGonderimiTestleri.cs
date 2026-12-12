using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Raporlar;

namespace Sds.UnitTests.Raporlar;

/// <summary>GEREKSINIMLER-v2 §4: Taslak → Gönderildi → (Revizyon İstendi → Taslak) …, değişen sınav taslağa döner, geçmiş saklanır.</summary>
public class RaporGonderimiTestleri
{
    private static readonly DateTimeOffset Zaman = new(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Hoca = Guid.NewGuid();
    private static readonly Guid Baskan = Guid.NewGuid();

    private static RaporGonderimi Yeni() => new(Guid.NewGuid(), Guid.NewGuid(), RaporTuru.SinavAnalizi, SinavTuru.Vize);

    [Fact]
    public void Tam_dongu_ve_gecmis()
    {
        var r = Yeni();
        r.Durum.Should().Be(RaporDurumu.Taslak);

        r.Gonder(Hoca, "Hoca", Zaman);
        r.Durum.Should().Be(RaporDurumu.Gonderildi);
        r.GonderimTarihi.Should().Be(Zaman);

        r.RevizyonIste(Baskan, "Başkan", Zaman.AddHours(1), "  3. sorunun çıktısı yanlış  ");
        r.Durum.Should().Be(RaporDurumu.RevizyonIstendi);
        r.RevizyonAciklamasi.Should().Be("3. sorunun çıktısı yanlış");

        r.TaslagaDondur(Zaman.AddHours(2), "Sınav değiştirildi").Should().BeTrue();
        r.Durum.Should().Be(RaporDurumu.Taslak);
        r.RevizyonAciklamasi.Should().NotBeNull("düzeltirken hoca isteği görmeye devam eder");

        r.Gonder(Hoca, "Hoca", Zaman.AddHours(3));
        r.RevizyonAciklamasi.Should().BeNull();
        r.Gecmis.Select(g => g.Durum).Should().Equal(
            RaporDurumu.Gonderildi, RaporDurumu.RevizyonIstendi, RaporDurumu.Taslak, RaporDurumu.Gonderildi);
        r.Gecmis.ElementAt(2).KullaniciId.Should().BeNull();
    }

    [Fact]
    public void Revizyondaki_rapor_dogrudan_yeniden_gonderilebilir()
    {
        var r = Yeni();
        r.Gonder(Hoca, "Hoca", Zaman);
        r.RevizyonIste(Baskan, "Başkan", Zaman, "Eksik");

        r.Gonder(Hoca, "Hoca", Zaman);

        r.Durum.Should().Be(RaporDurumu.Gonderildi);
    }

    [Fact]
    public void Gecersiz_gecisler_reddedilir()
    {
        var r = Yeni();
        var revizyon = () => r.RevizyonIste(Baskan, "Başkan", Zaman, "x");
        revizyon.Should().Throw<IsKuraliHatasi>("taslak rapor için revizyon istenemez");

        r.Gonder(Hoca, "Hoca", Zaman);
        var tekrar = () => r.Gonder(Hoca, "Hoca", Zaman);
        tekrar.Should().Throw<IsKuraliHatasi>();
        var bos = () => r.RevizyonIste(Baskan, "Başkan", Zaman, "  ");
        bos.Should().Throw<IsKuraliHatasi>();
        var uzun = () => r.RevizyonIste(Baskan, "Başkan", Zaman, new string('a', RaporGonderimi.AciklamaEnUzun + 1));
        uzun.Should().Throw<IsKuraliHatasi>();
    }

    [Fact]
    public void Taslak_rapor_taslaga_donunce_gecmis_degismez()
    {
        var r = Yeni();
        r.TaslagaDondur(Zaman, "x").Should().BeFalse();
        r.Gecmis.Should().BeEmpty();
    }

    [Fact]
    public void Sinav_turu_rapor_turuyle_uyumlu_olmali()
    {
        var donemdeSinav = () => new RaporGonderimi(Guid.NewGuid(), Guid.NewGuid(), RaporTuru.DonemDegerlendirmesi, SinavTuru.Final);
        var sinavsizAnaliz = () => new RaporGonderimi(Guid.NewGuid(), Guid.NewGuid(), RaporTuru.SinavAnalizi, null);
        donemdeSinav.Should().Throw<ArgumentException>();
        sinavsizAnaliz.Should().Throw<ArgumentException>();
    }
}
