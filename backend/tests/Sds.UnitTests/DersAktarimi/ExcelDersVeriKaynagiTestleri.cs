using ClosedXML.Excel;
using FluentAssertions;
using Sds.Application.DersAktarimi;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Infrastructure.Dosyalar;
using Sds.OrnekVeri;

namespace Sds.UnitTests.DersAktarimi;

/// <summary>Bologna verisinin Excel şablonu: şablon kendi okuyucusuyla okunur; hatalı satırlar satır numarasıyla bildirilir.</summary>
public class ExcelDersVeriKaynagiTestleri
{
    private static readonly ExcelDersVeriKaynagi Kaynak = new();

    private static Task<DersVerisi> OkuAsync(byte[] icerik) => Kaynak.OkuAsync(new DersKaynagiIstegi(new MemoryStream(icerik), "veri.xlsx"));

    private static byte[] Duzenle(Action<XLWorkbook> degistir)
    {
        using var kitap = new XLWorkbook(new MemoryStream(ExcelDersVeriKaynagi.Yaz(OrnekDersVerisi.Olustur()).Icerik));
        degistir(kitap);
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    [Fact]
    public async Task Ornek_dolu_sablon_aynen_okunur()
    {
        var ornek = OrnekDersVerisi.Olustur();

        var okunan = await OkuAsync(ExcelDersVeriKaynagi.Yaz(ornek).Icerik);

        okunan.Hatalar.Should().BeEmpty();
        okunan.Dersler.Should().Equal(ornek.Dersler);
        okunan.Ciktilar.Should().Equal(ornek.Ciktilar);
        okunan.Personel.Should().Equal(ornek.Personel);
        okunan.Atamalar.Should().Equal(ornek.Atamalar);
        okunan.Dersler[0].Sinif.Should().Be(3);
        okunan.Personel.Single(p => p.AdSoyad == "Emre Koç").Should().Match<KaynakPersonel>(p => p.OgretimElemani && p.Yardimci);
    }

    [Fact]
    public async Task Bos_sablon_derssiz_oldugu_icin_hata_verir_sayfalar_ve_aciklama_vardir()
    {
        var sablon = Kaynak.Sablon();
        using var kitap = new XLWorkbook(new MemoryStream(sablon.Icerik));
        kitap.Worksheets.Select(w => w.Name).Should().Equal("Açıklama", "Dersler", "ÖğrenmeÇıktıları", "Personel", "DersAtamaları");
        kitap.Worksheet("Dersler").Cell(1, 1).GetString().Should().Be("Ders Kodu");

        var okunan = await OkuAsync(sablon.Icerik);

        okunan.Hatalar.Should().ContainSingle().Which.Mesaj.Should().Contain("hiç ders yok");
    }

    [Fact]
    public async Task Sutun_sirasi_ve_buyuk_kucuk_harf_serbest_turkce_degerler_anlasilir()
    {
        var icerik = Duzenle(k =>
        {
            var s = k.Worksheet("Dersler");
            s.Column(1).InsertColumnsBefore(1);
            s.Cell(1, 1).Value = "Not";
            s.Cell(1, 2).Value = "DERS KODU";
            s.Cell(2, 2).Value = "bil 301";
            s.Cell(2, 5).Value = "GÜZ YARIYILI";
            s.Cell(2, 6).Value = "nö+iö";
            s.Cell(2, 7).Value = "3,5";
            k.Worksheet("Personel").Cell(2, 5).Value = "Yardımcı Öğretim Elemanı";
        });

        var okunan = await OkuAsync(icerik);

        okunan.Hatalar.Should().BeEmpty();
        okunan.Dersler[0].Should().Match<KaynakDers>(d =>
            d.Kod == "BIL 301" && d.Donem == Donem.Guz && d.OgretimTuru == OgretimTuru.NormalVeIkinciOgretim && d.Kredi == 3.5m);
        okunan.Personel[0].Should().Match<KaynakPersonel>(p => p.Yardimci && !p.OgretimElemani);
    }

    [Fact]
    public async Task Hatali_satirlar_sayfa_ve_satir_numarasiyla_bildirilir_digerleri_okunur()
    {
        var icerik = Duzenle(k =>
        {
            var d = k.Worksheet("Dersler");
            d.Cell(3, 4).Value = "Yaz";              // dönem
            d.Cell(4, 3).Value = 13;                 // yarıyıl
            d.Cell(5, 1).Value = "BIL301";           // aynı dönemde tekrar
            k.Worksheet("ÖğrenmeÇıktıları").Cell(3, 2).Value = "iki";
            k.Worksheet("Personel").Cell(5, 2).Value = "e-posta-yok";
            k.Worksheet("Personel").Cell(6, 5).Value = "Dekan";
            k.Worksheet("DersAtamaları").Cell(2, 3).Value = "Öğretim Elemanı, Yardımcı";
        });

        var okunan = await OkuAsync(icerik);

        okunan.Hatalar.Select(h => (h.Sayfa, h.Satir)).Should().BeEquivalentTo(new[]
        {
            ("Dersler", 3), ("Dersler", 4), ("Dersler", 5), ("ÖğrenmeÇıktıları", 3), ("Personel", 5), ("Personel", 6), ("DersAtamaları", 2),
        });
        okunan.Hatalar.Single(h => h.Sayfa == "Dersler" && h.Satir == 3).Mesaj.Should().Contain("Güz");
        okunan.Hatalar.Single(h => h.Sayfa == "Personel" && h.Satir == 6).Mesaj.Should().Contain("Dekan");
        okunan.Dersler.Should().HaveCount(OrnekDersVerisi.Olustur().Dersler.Count - 3);
    }

    [Fact]
    public async Task Eksik_sayfa_ve_zorunlu_sutun_bildirilir()
    {
        var icerik = Duzenle(k =>
        {
            k.Worksheet("Personel").Delete();
            k.Worksheet("DersAtamaları").Cell(1, 2).Value = "Kişi";
        });

        var okunan = await OkuAsync(icerik);

        okunan.Hatalar.Select(h => h.Mesaj).Should().Contain(m => m.Contains("\"Personel\" sayfası bulunamadı"))
            .And.Contain(m => m.Contains("\"E-posta\" sütunu bulunamadı"));
    }

    [Fact]
    public async Task Excel_olmayan_dosya_reddedilir()
    {
        var oku = () => OkuAsync("düz metin"u8.ToArray());

        await oku.Should().ThrowAsync<IsKuraliHatasi>().WithMessage("*Excel*");
    }
}
