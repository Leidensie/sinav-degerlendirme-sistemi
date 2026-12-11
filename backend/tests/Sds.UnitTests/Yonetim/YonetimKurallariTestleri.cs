using FluentAssertions;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.Notlandirma;

namespace Sds.UnitTests.Yonetim;

public class KullaniciRolTestleri
{
    private static Kullanici Yeni(Rol rol) => new("Ali Veli", "ali@selcuk.edu.tr", "12345", null, rol, "hash");

    [Fact]
    public void Rol_degisince_damga_yenilenir_eski_tokenlar_gecersiz_olur()
    {
        var k = Yeni(Rol.OgretimElemani);
        var damga = k.GuvenlikDamgasi;

        k.RolleriDegistir(Rol.OgretimElemani | Rol.Dekanlik);

        k.RoluVar(Rol.Dekanlik).Should().BeTrue();
        k.GuvenlikDamgasi.Should().NotBe(damga);
    }

    [Fact]
    public void Rolsuz_birakilamaz() =>
        FluentActions.Invoking(() => Yeni(Rol.Dekanlik).RolleriDegistir(Rol.Yok)).Should().Throw<IsKuraliHatasi>();

    [Fact]
    public void Ayni_rol_verilince_damga_degismez()
    {
        var k = Yeni(Rol.OgretimElemani);
        var damga = k.GuvenlikDamgasi;

        k.RolleriDegistir(Rol.OgretimElemani);

        k.GuvenlikDamgasi.Should().Be(damga);
    }
}

public class DersEgitmenTestleri
{
    private static readonly Guid Hoca = Guid.NewGuid();

    private static Ders Yeni() => new("BIL301", "Veri Yapıları", Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid(), DateTimeOffset.UnixEpoch, egitmenId: Hoca);

    [Fact]
    public void Egitmen_cikarilir()
    {
        var ders = Yeni();
        var diger = Guid.NewGuid();
        ders.EgitmenEkle(diger);

        ders.EgitmenCikar(Hoca);

        ders.Egitmenler.Select(e => e.KullaniciId).Should().Equal(diger);
    }

    [Fact]
    public void Son_egitmen_cikarilamaz() =>
        FluentActions.Invoking(() => Yeni().EgitmenCikar(Hoca)).Should().Throw<IsKuraliHatasi>().WithMessage("*en az bir eğitmeni*");

    [Fact]
    public void Egitmen_olmayan_cikarilamaz() =>
        FluentActions.Invoking(() => Yeni().EgitmenCikar(Guid.NewGuid())).Should().Throw<IsKuraliHatasi>();
}

/// <summary>Birden fazla harf şeması ve sürüm (GEREKSINIMLER §10, §11).</summary>
public class HarfSemasiKataloguTestleri
{
    private static readonly HarfAraligi[] Yedili = [.. HarfNotuSemasi.Varsayilan.Araliklar];

    [Fact]
    public void Degismeyen_sema_ayni_surumde_kalir()
    {
        var (liste, secilen) = HarfSemasiKatalogu.Kaydet([HarfNotuSemasi.Varsayilan], "Varsayılan", Yedili);

        secilen.Should().Be(HarfNotuSemasi.Varsayilan);
        secilen.AyniMi(HarfNotuSemasi.Varsayilan).Should().BeTrue();
        liste.Should().ContainSingle();
    }

    [Fact]
    public void Alt_siniri_degisen_sema_yeni_surum_alir()
    {
        HarfAraligi[] yeni = [new("AA", 90), new("BA", 85), new("BB", 80), new("CB", 70), new("CC", 65), new("DC", 50), new("FF", 0)];

        var (liste, secilen) = HarfSemasiKatalogu.Kaydet([HarfNotuSemasi.Varsayilan], "varsayılan", yeni);

        secilen.Ad.Should().Be("Varsayılan", "ad büyük/küçük harf farkıyla aynı şema sayılır, adı korunur");
        secilen.Surum.Should().Be(2);
        secilen.Araliklar.Should().Equal(yeni);
        liste.Should().ContainSingle().Which.Should().Be(secilen);
    }

    [Fact]
    public void Yeni_adli_sema_birinci_surumle_eklenir()
    {
        HarfAraligi[] dortlu = [new("A", 85), new("B", 70), new("C", 55), new("F", 0)];

        var (liste, secilen) = HarfSemasiKatalogu.Kaydet([HarfNotuSemasi.Varsayilan], "  Dörtlü ", dortlu);

        secilen.Ad.Should().Be("Dörtlü");
        secilen.Surum.Should().Be(1);
        secilen.Araliklar.Should().Equal(dortlu);
        liste.Select(s => s.Ad).Should().Equal("Varsayılan", "Dörtlü");
    }

    [Fact]
    public void Harfler_buyuk_harfe_ve_bosluksuz_cevrilir()
    {
        var (_, secilen) = HarfSemasiKatalogu.Kaydet([], "Yeni", [new(" aa ", 50), new("ff", 0)]);

        secilen.Harfler().Should().Equal("AA", "FF");
    }

    [Fact]
    public void Gecersiz_sema_kaydedilmez() =>
        FluentActions.Invoking(() => HarfSemasiKatalogu.Kaydet([], "Bozuk", [new("AA", 50), new("BA", 60), new("FF", 0)]))
            .Should().Throw<IsKuraliHatasi>().WithMessage("*azalan*");

    [Fact]
    public void Kullanimdaki_sema_silinemez_digeri_silinir()
    {
        var ikinci = new HarfNotuSemasi("İkinci", 1, [new("A", 50), new("F", 0)]);

        FluentActions.Invoking(() => HarfSemasiKatalogu.Sil([HarfNotuSemasi.Varsayilan, ikinci], "Varsayılan", etkinSema: "Varsayılan"))
            .Should().Throw<IsKuraliHatasi>();
        HarfSemasiKatalogu.Sil([HarfNotuSemasi.Varsayilan, ikinci], "ikinci", etkinSema: "Varsayılan").Should().Equal(HarfNotuSemasi.Varsayilan);
    }
}
