using FluentAssertions;
using Sds.Domain.Ogrenciler;

namespace Sds.UnitTests.Ogrenciler;

public class ListeBirlestirmeTestleri
{
    private static ListeKaydi K(int dosya, int satir, string no, string ad) => new(Guid.NewGuid(), dosya, satir, no, ad);

    [Fact]
    public void Iki_sube_listesi_birlesir()
    {
        var a = K(1, 5, "233301014", "Ali Yılmaz");
        var b = K(2, 5, "233301015", "Ayşe Kaya");

        var sonuc = ListeBirlestirme.Birlestir([b, a]);

        sonuc.Kayitlar.Should().Equal(a, b);
        sonuc.Hatalar.Should().BeEmpty();
        sonuc.Uyarilar.Should().BeEmpty();
    }

    [Fact]
    public void Iki_listede_ayni_numara_ve_ayni_ad_tek_kayit_ve_uyaridir()
    {
        var ilk = K(1, 5, "233301014", "ALİ YILMAZ");

        var sonuc = ListeBirlestirme.Birlestir([ilk, K(2, 9, "233301014", "Ali  Yılmaz")]);

        sonuc.Kayitlar.Should().Equal(ilk);
        sonuc.Uyarilar.Should().ContainSingle().Which.Mesaj.Should().StartWith("233301014 numarası iki sınıf listesinde de var");
    }

    [Fact]
    public void Iki_listede_ayni_numara_farkli_ad_hatadir_ve_iki_kayit_da_alinmaz()
    {
        var sonuc = ListeBirlestirme.Birlestir([K(1, 5, "233301014", "Ali Yılmaz"), K(2, 9, "233301014", "Veli Kaya"), K(1, 6, "233301015", "Can Er")]);

        sonuc.Kayitlar.Select(k => k.OgrenciNo).Should().Equal("233301015");
        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should()
            .Be("233301014 numarası iki sınıf listesinde farklı adlarla geçiyor (1. liste 5. satır 'Ali Yılmaz' / 2. liste 9. satır 'Veli Kaya'). Bu numaralı kayıtlar alınmadı.");
    }
}

public class AdSoyadUyumuTestleri
{
    [Theory]
    [InlineData("ŞERİFE ÇAKIR", "Şerife Çakır", true)]
    [InlineData("SERIFE CAKIR", "Şerife Çakır", true)]
    [InlineData("MUSTAFA KEMAL YILDIRIMOG", "Mustafa Kemal Yıldırımoğlu", true)]
    [InlineData("AHMET YILMAZ", "Ayşe Yılmaz", false)]
    [InlineData("", "Ayşe Yılmaz", false)]
    public void Optikteki_ad_ascii_ve_kesilme_hosgorusuyle_karsilastirilir(string optikteki, string listedeki, bool uyumlu)
    {
        Sds.Domain.Ogrenciler.AdSoyadKurali.UyumluMu(optikteki, listedeki).Should().Be(uyumlu);
    }
}
