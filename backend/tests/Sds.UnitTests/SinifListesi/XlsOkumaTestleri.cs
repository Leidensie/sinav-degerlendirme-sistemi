using FluentAssertions;
using Sds.Application.PuanListesi;
using Sds.Infrastructure.Dosyalar;
using Sds.UnitTests.Sahte;

namespace Sds.UnitTests.SinifListesi;

/// <summary>Eski Excel biçimi (.xls) okuyucuların hepsinde .xlsx ile aynı sonucu vermeli.</summary>
public class XlsOkumaTestleri
{
    [Fact]
    public async Task Xls_sinif_listesi_okunur_satir_numaralari_ve_bastaki_sifirlar_korunur()
    {
        using var dosya = XlsYardimcisi.Olustur(
        [
            ["T.C. SELÇUK ÜNİVERSİTESİ"],
            ["BIL101 Programlamaya Giriş"],
            [],
            ["Sıra No", "Öğrenci No", "Adı", "Soyadı"],
            [1, "003301090", "Çiğdem", "ŞAHİN"],
            [],
            [2, 233301015, "İrem Nur", "IŞIK"],
            [3, 3301091, "Oğuz", "GÜLER"],
        ], sifirBicimliSutun: 2);

        var sonuc = await new SinifListesiOkuyucu().OkuAsync(dosya);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SayfaAdi.Should().Be("Liste");
        sonuc.BaslikSatiri.Should().Be(4);
        sonuc.Ogrenciler.Should().BeEquivalentTo(new[]
        {
            new { SatirNo = 5, OgrenciNo = "003301090", AdSoyad = "Çiğdem ŞAHİN" },
            new { SatirNo = 7, OgrenciNo = "233301015", AdSoyad = "İrem Nur IŞIK" },
            new { SatirNo = 8, OgrenciNo = "003301091", AdSoyad = "Oğuz GÜLER" },
        }, o => o.WithStrictOrdering());
    }

    [Fact]
    public async Task Xls_soru_bazli_puan_listesi_okunur()
    {
        using var dosya = XlsYardimcisi.Olustur(
        [
            ["Öğrenci No", "Adı Soyadı", "S1", "S2", "S3", "Toplam"],
            ["233301014", "Ahmet Yılmaz", 10, 7.5, 0, 17.5],
            ["233301015", "Ayşe Demir", "G", null, null, null],
        ]);

        var sonuc = await new PuanListesiOkuyucu().OkuAsync(dosya, PuanListesiSecenekleri.SinavPuani);

        sonuc.Hatalar.Should().BeEmpty();
        sonuc.SoruSayisi.Should().Be(3);
        sonuc.Satirlar[0].Puan.Should().Be(17.5m);
        sonuc.Satirlar[0].SoruPuanlari.Should().Equal(10m, 7.5m, 0m);
        sonuc.Satirlar[1].Puan.Should().BeNull();
    }

    [Fact]
    public async Task Xls_ek_not_ve_gano_listeleri_okunur()
    {
        using var ekNot = XlsYardimcisi.Olustur(
        [
            ["OGRENCINO", "ADSOYAD", "SINAVNOTU"],
            ["233301014", "AHMET YILMAZ", 90],
            ["233301015", "AYŞE DEMİR", "75,5"],
        ]);
        using var gano = XlsYardimcisi.Olustur([["OGRENCINO", "GANO"], ["233301014", 2.6]]);

        var okuyucu = new PuanListesiOkuyucu();
        var ekNotSonuc = await okuyucu.OkuAsync(ekNot, PuanListesiSecenekleri.EkNot);
        var ganoSonuc = await okuyucu.OkuAsync(gano, PuanListesiSecenekleri.Gano);

        ekNotSonuc.Hatalar.Should().BeEmpty();
        ekNotSonuc.Satirlar.Select(s => s.Puan).Should().Equal(90m, 75.5m);
        ganoSonuc.Satirlar.Should().ContainSingle().Which.Puan.Should().Be(2.6m);
    }

    [Fact]
    public async Task Bozuk_dosya_her_iki_bicimi_anan_hata_verir()
    {
        var sonuc = await new SinifListesiOkuyucu().OkuAsync(new MemoryStream("düz metin"u8.ToArray()));

        sonuc.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain(".xlsx").And.Contain(".xls ");
    }

    [Fact]
    public async Task Xls_imzali_ama_bozuk_dosya_istisna_firlatmaz()
    {
        byte[] bayt = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, 0, 0, 0, 0];

        var sonuc = await new SinifListesiOkuyucu().OkuAsync(new MemoryStream(bayt));

        sonuc.Hatalar.Should().ContainSingle();
    }
}
