using ClosedXML.Excel;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using FluentAssertions;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;
using Sds.Domain.Raporlama;
using Sds.Domain.Sinavlar;
using Sds.Infrastructure.Raporlar;

namespace Sds.UnitTests.Raporlama;

/// <summary>TF-BM-SBA-01 Excel'i: SinavFormuElleHesapTestleri'ndeki elle hesaplanmış örnekle.</summary>
public class SinavFormuRaporuTestleri
{
    private static readonly FormOgrencisi[] Ogrenciler =
    [
        new("001", "Bir", 92, [25, 25, 22, 20]),
        new("002", "İki", 70, [20, 20, 15, 15]),
        new("003", "Üç", 61, [25, 16, 10, 10]),
        new("004", "Dört", 10, [5, 5, 0, 0]),
        new("005", "Beş", null, null),
        new("006", "Altı", 57, [20, 17, 10, 10]),
        new("007", "Yedi", 70, null),
    ];

    private static SinavFormuVerisi Veri(int soruSayisi = 4, DateOnly? tarih = null)
    {
        var puanlar = Enumerable.Repeat(100m / soruSayisi, soruSayisi).ToList();
        var ogrenciler = soruSayisi == 4
            ? Ogrenciler
            : Ogrenciler.Select(o => o with { SoruPuanlari = o.SoruPuanlari is null ? null : puanlar.Select(_ => 1m).ToList() }).ToArray();
        var hesap = SinavFormuKurali.Hesapla(ogrenciler, puanlar, 100, puanlar.Select((_, i) => (decimal?)(i * 10 % 100)).ToList());
        return new SinavFormuVerisi(
            new GenelBilgiDto("BIL301", "Veri Yapıları", "2026-2027", Donem.Guz, SinavTuru.Final, SinavFormati.AcikUclu, soruSayisi, 100, 1, null, tarih),
            OgretimTuru.NormalVeIkinciOgretim,
            3,
            ["Dr. Öğr. Üyesi Deneme Hoca"],
            1,
            50,
            ZorlukEsikleri.Varsayilan,
            hesap,
            ogrenciler,
            [
                new CiktiAnaliziDto(Guid.NewGuid(), Guid.NewGuid(), "ÖÇ1", "Algoritma analizi yapar.", [1, 2], 50, 64m, 71.43m, 5, 3),
                new CiktiAnaliziDto(Guid.NewGuid(), Guid.NewGuid(), "ÖÇ2", "Bağlı olmayan çıktı.", [], 0, null, null, 0, 0),
            ]);
    }

    private static XLWorkbook Ac(byte[] icerik) => new(new MemoryStream(icerik));

    private static IXLCell Bul(IXLWorksheet s, string metin) =>
        s.CellsUsed().FirstOrDefault(c => c.GetString() == metin) ?? throw new InvalidOperationException($"'{metin}' hücresi yok.");

    [Fact]
    public void Uc_sayfa_ve_dosya_adi()
    {
        var dosya = new SinavFormuRaporu().Olustur(Veri());

        dosya.DosyaAdi.Should().Be("BIL301_FINAL_TF-BM-SBA-01.xlsx");
        using var kitap = Ac(dosya.Icerik);
        kitap.Worksheets.Select(w => w.Name).Should().Equal("Analiz", "Liste", "İOK Kağıt");
    }

    [Fact]
    public void Sinav_tarihi_girildiyse_yazilir_girilmediyse_bos_kalir()
    {
        using var tarihli = Ac(new SinavFormuRaporu().Olustur(Veri(tarih: new DateOnly(2026, 11, 4))).Icerik);
        Bul(tarihli.Worksheet("Analiz"), "Sınav Tarihi").CellRight(5).GetString().Should().Be("04.11.2026");

        using var tarihsiz = Ac(new SinavFormuRaporu().Olustur(Veri()).Icerik);
        Bul(tarihsiz.Worksheet("Analiz"), "Sınav Tarihi").CellRight(5).GetString().Should().BeEmpty();
    }

    [Fact]
    public void Hicbir_hucrede_formul_ve_hata_yok()
    {
        using var kitap = Ac(new SinavFormuRaporu().Olustur(Veri()).Icerik);

        foreach (var s in kitap.Worksheets)
        {
            s.CellsUsed().Should().NotContain(c => c.HasFormula, $"{s.Name} sayfası değerle yazılmalı");
            s.CellsUsed().Select(c => c.GetString()).Should().NotContain(m => m.StartsWith('#'), "#DEĞER! vb. hata olmamalı");
        }
    }

    [Fact]
    public void Analiz_sayfasi_elle_hesaplanan_degerleri_icerir()
    {
        using var kitap = Ac(new SinavFormuRaporu().Olustur(Veri()).Icerik);
        var s = kitap.Worksheet("Analiz");

        Bul(s, "T.C. SELÇUK ÜNİVERSİTESİ");
        Bul(s, "TF-BM-SBA-01");
        Bul(s, "Veri Yapıları (NÖ+İÖ)");
        Bul(s, "Dr. Öğr. Üyesi Deneme Hoca");

        Bul(s, "Ortalama (0–15 dahil)").CellRight().GetDouble().Should().Be(60);
        Bul(s, "Ortalama (0–15 hariç)").CellRight(5).GetDouble().Should().Be(70);
        Bul(s, "Standart Sapma").CellRight().GetDouble().Should().Be(27.33);
        Bul(s, "Girmeyen Öğrenci Sayısı").CellRight(5).GetDouble().Should().Be(1);

        var aralik = Bul(s, "Puan Aralığı");
        Enumerable.Range(1, 9).Select(i => aralik.CellRight(i).GetString()).Should()
            .Equal("88–100", "80–87", "73–79", "66–72", "60–65", "55–59", "50–54", "16–49", "0–15");
        Enumerable.Range(1, 9).Select(i => aralik.CellBelow().CellRight(i).GetDouble()).Should().Equal(1, 0, 0, 2, 1, 1, 0, 0, 1);
        aralik.CellBelow(2).CellRight(4).GetDouble().Should().Be(33.33);

        var ort = Bul(s, "Sınıf Ortalaması");
        Enumerable.Range(1, 4).Select(i => ort.CellRight(i).GetDouble()).Should().Equal(19, 16.6, 11.4, 11);

        // Matris: ÖÇ1 → 1, 2. sorular.
        var oc1 = s.CellsUsed().Where(c => c.GetString() == "ÖÇ1").Last();
        Enumerable.Range(1, 4).Select(i => oc1.CellRight(i).GetString()).Should().Equal("x", "x", "", "");
        Bul(s, "Başarı %64,0 · Ulaşan %71,4");
        Bul(s, "Hesaplanamadı");
    }

    [Fact]
    public void Liste_sayfasi_ortalama_satiri_ve_tum_ogrenciler()
    {
        using var kitap = Ac(new SinavFormuRaporu().Olustur(Veri()).Icerik);
        var s = kitap.Worksheet("Liste");

        s.Cell(3, 1).GetString().Should().Be("Sıra No");
        s.Cell(3, 5).GetString().Should().Be("S1");
        s.Cell(4, 1).GetString().Should().Be("Sorulara göre ort. puanlar");
        s.Cell(4, 4).GetDouble().Should().Be(60);
        Enumerable.Range(5, 4).Select(c => s.Cell(4, c).GetDouble()).Should().Equal(19, 16.6, 11.4, 11);

        s.Cell(6, 2).GetString().Should().Be("001");
        s.Cell(6, 4).GetDouble().Should().Be(92);
        s.Cell(10, 4).GetString().Should().Be("Girmedi");
        s.Cell(12, 2).GetString().Should().Be("007");
        s.Cell(12, 5).IsEmpty().Should().BeTrue("elle puan girilen öğrencinin soru puanı yok");
    }

    [Fact]
    public void Iok_basliklari_hesaplanmis_puan_icerir()
    {
        using var kitap = Ac(new SinavFormuRaporu().Olustur(Veri()).Icerik);
        var s = kitap.Worksheet("İOK Kağıt");

        Enumerable.Range(4, 3).Select(c => s.Cell(4, c).GetString()).Should()
            .Equal("İyi Kağıt (92 puan)", "Orta Kağıt (61 puan)", "Kötü Kağıt (10 puan)");
        Enumerable.Range(4, 3).Select(c => s.Cell(5, c).GetString()).Should().Equal("001", "003", "004");
        Enumerable.Range(4, 3).Select(c => s.Cell(7, c).GetDouble()).Should().Equal(25, 25, 5);
        s.Cell(11, 1).GetString().Should().Be("Soru puanları toplamı");
        Enumerable.Range(4, 3).Select(c => s.Cell(11, c).GetDouble()).Should().Equal(92, 61, 10);
    }

    [Fact]
    public void Grafikler_yerel_Excel_grafigi_ve_sema_gecerli()
    {
        var icerik = new SinavFormuRaporu().Olustur(Veri()).Icerik;

        using var belge = SpreadsheetDocument.Open(new MemoryStream(icerik), false);
        var analiz = belge.WorkbookPart!.WorksheetParts.Single(p => p.DrawingsPart is not null);
        analiz.DrawingsPart!.ChartParts.Should().HaveCount(2);
        var formuller = analiz.DrawingsPart.ChartParts.SelectMany(c => c.ChartSpace.Descendants<DocumentFormat.OpenXml.Drawing.Charts.Formula>())
            .Select(f => f.Text).ToList();
        formuller.Should().Contain(["'Liste'!$E$3:$H$3", "'Liste'!$E$4:$H$4", "'Analiz'!$B$21:$J$21", "'Analiz'!$B$22:$J$22"]);

        var hatalar = new OpenXmlValidator().Validate(belge).Select(h => $"{h.Part?.Uri}: {h.Description}").ToList();
        hatalar.Should().BeEmpty();
    }

    [Fact]
    public void Yirmiden_fazla_soru_bloklara_bolunur()
    {
        using var kitap = Ac(new SinavFormuRaporu().Olustur(Veri(soruSayisi: 45)).Icerik);
        var s = kitap.Worksheet("Analiz");

        var bloklar = s.CellsUsed().Where(c => c.GetString() == "Soru No").ToList();
        bloklar.Should().HaveCount(3);
        bloklar[1].CellRight().GetDouble().Should().Be(21);
        bloklar[2].CellRight(5).GetDouble().Should().Be(45);
        bloklar[2].CellRight(6).IsEmpty().Should().BeTrue();
    }

    [Fact]
    public void Soru_bazli_puan_yoksa_iok_secilemez_der()
    {
        var veri = Veri();
        var ogrenciler = veri.Liste.Select(o => o with { SoruPuanlari = null }).ToList();
        veri = veri with { Liste = ogrenciler, Hesap = SinavFormuKurali.Hesapla(ogrenciler, [25, 25, 25, 25], 100, [null, null, null, null]) };

        using var kitap = Ac(new SinavFormuRaporu().Olustur(veri).Icerik);

        kitap.Worksheet("İOK Kağıt").Cell(4, 1).GetString().Should().Contain("seçilemedi");
        Bul(kitap.Worksheet("Analiz"), "Soru bazlı puan olmadığı için soru ortalamaları ve zorluk dereceleri hesaplanamadı.");
    }
}
