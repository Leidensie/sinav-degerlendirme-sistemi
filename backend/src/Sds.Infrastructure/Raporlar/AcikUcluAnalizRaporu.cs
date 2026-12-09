using ClosedXML.Excel;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Açık uçlu sınav analizinin sade Excel'i (GEREKSINIMLER §9.2): Özet, Sorular, Öğrenme Çıktıları (+ öğrenci çıktı başarıları).
/// Soru bazlı puan yoksa çıktı başarısı "Hesaplanamadı" yazılır, %0 yazılmaz. Değerler hesaplanmış olarak yazılır.
/// </summary>
public class AcikUcluAnalizRaporu : IRaporOlusturucu<AcikUcluAnalizRaporVerisi>
{
    public const string SoruBazliYok = "Soru bazlı puan olmadığı için hesaplanamadı";
    private const string Yok = "-";

    public RaporDosyasi Olustur(AcikUcluAnalizRaporVerisi veri)
    {
        var a = veri.Analiz;
        var tur = DersSilmeKurali.SinavTuruAdi(a.Genel.SinavTuru);
        using var kitap = new XLWorkbook();
        Ozet(kitap.AddWorksheet("Özet"), a, tur);
        Sorular(kitap.AddWorksheet("Sorular"), a);
        Ciktilar(kitap.AddWorksheet("Öğrenme Çıktıları"), a);
        return RaporYardimcisi.Kaydet(
            kitap, $"{RaporYardimcisi.DosyaAdiParcasi(a.Genel.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(tur)}_Acik_Uclu_Analiz.xlsx");
    }

    private static void Ozet(IXLWorksheet s, AcikUcluAnaliziDto a, string tur)
    {
        var g = a.Genel;
        s.Cell(1, 1).Value = $"{g.DersKodu} – {g.DersAdi}";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 13;
        s.Cell(2, 1).Value = $"{tur} sınavı · Açık Uçlu Sınav Analizi";

        (string Ad, XLCellValue Deger)[] satirlar =
        [
            ("Akademik yıl / dönem", $"{g.AkademikYil} {(g.Donem == Donem.Guz ? "Güz" : "Bahar")}"),
            ("Sınav tarihi", RaporYardimcisi.TarihYaz(g.SinavTarihi) ?? Yok),
            ("Sınav formatı", "Açık uçlu"),
            ("Soru sayısı", g.SoruSayisi),
            ("Maksimum puan", g.MaksPuan),
            ("Toplam öğrenci", a.Ozet.Toplam),
            ("Sınava giren", a.Ozet.Giren),
            ("Ortalama", Deger(a.Ozet.Ortalama)),
            ("Medyan", Deger(a.Ozet.Medyan)),
            ("Standart sapma", Deger(a.Ozet.StdSapma)),
            ("En yüksek", Deger(a.Ozet.EnYuksek)),
            ("En düşük", Deger(a.Ozet.EnDusuk)),
            ($"Başarı oranı (≥ {a.Kurallar.GecmeEsigi:0.##}), %", Deger(a.BasariOrani)),
            ("Başarılı öğrenci", a.BasariliSayisi),
            ("Çıktıya ulaşma eşiği, %", a.Kurallar.CiktiEsigi),
            ("Soru bazlı puanı olan öğrenci", a.SoruBazliOgrenciSayisi),
        ];
        var r = 3;
        foreach (var (ad, deger) in satirlar)
        {
            r++;
            s.Cell(r, 1).Value = ad;
            s.Cell(r, 2).Value = deger;
            s.Cell(r, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }

        if (a.SoruBazliPuanYok)
        {
            r++;
            s.Cell(r, 1).Value = $"Not: {SoruBazliYok} öğrenme çıktısı başarısı ve soru analizi.";
        }
        else if (a.SoruPuansizGirenSayisi > 0)
        {
            r++;
            s.Cell(r, 1).Value = $"Not: {a.SoruPuansizGirenSayisi} öğrencinin soru bazlı puanı yok; soru ve çıktı analizine katılmadı.";
        }

        r += 2;
        s.Cell(r, 1).Value = "Puan aralığı (%)";
        s.Cell(r, 2).Value = "Öğrenci sayısı";
        RaporYardimcisi.BaslikSatiri(s.Row(r), 2);
        for (var i = 0; i < a.PuanDagilimi.Count; i++)
        {
            r++;
            s.Cell(r, 1).Value = $"{i * 10}–{(i + 1) * 10}";
            s.Cell(r, 2).Value = a.PuanDagilimi[i];
        }

        r += 2;
        s.Cell(r, 1).Value = $"Harf notu ({a.HarfSemasi.Ad}, sürüm {a.HarfSemasi.Surum})";
        s.Cell(r, 2).Value = "Öğrenci sayısı";
        RaporYardimcisi.BaslikSatiri(s.Row(r), 2);
        foreach (var h in a.HarfDagilimi)
        {
            r++;
            s.Cell(r, 1).Value = h.Harf;
            s.Cell(r, 2).Value = h.Sayi;
        }

        s.Columns().AdjustToContents();
        s.Column(1).Width = Math.Min(s.Column(1).Width, 50);
    }

    private static void Sorular(IXLWorksheet s, AcikUcluAnaliziDto a)
    {
        string[] basliklar = ["Soru", "Tam Puan", "Çıktılar", "Öğrenci", "Ortalama Puan", "Başarı %"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Length);
        var r = 1;
        foreach (var q in a.Sorular)
        {
            r++;
            s.Cell(r, 1).Value = q.SoruNo;
            s.Cell(r, 2).Value = Deger(q.TamPuan);
            s.Cell(r, 3).Value = string.Join(", ", q.Ciktilar);
            s.Cell(r, 4).Value = q.OgrenciSayisi;
            s.Cell(r, 5).Value = a.SoruBazliPuanYok ? SoruBazliYok : Deger(q.Ortalama);
            s.Cell(r, 6).Value = Deger(q.BasariYuzdesi);
        }

        s.Columns().AdjustToContents();
        s.SheetView.FreezeRows(1);
    }

    private static void Ciktilar(IXLWorksheet s, AcikUcluAnaliziDto a)
    {
        string[] basliklar = ["Çıktı", "Açıklama", "Sorular", "Toplam Puan", "Ortalama Başarı %", $"Ulaşan Öğrenci % (≥ %{a.Kurallar.CiktiEsigi:0.##})", "Ulaşan / Öğrenci"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Length);
        var r = 1;
        foreach (var c in a.Ciktilar)
        {
            r++;
            s.Cell(r, 1).Value = c.Kod;
            s.Cell(r, 2).Value = c.Aciklama;
            s.Cell(r, 3).Value = string.Join(", ", c.Sorular);
            s.Cell(r, 4).Value = Deger(c.ToplamPuan);
            s.Cell(r, 5).Value = c.Ortalama is not null ? Deger(c.Ortalama)
                : a.SoruBazliPuanYok ? SoruBazliYok
                : "Hesaplanamadı (soru bağlı değil)";
            s.Cell(r, 6).Value = Deger(c.UlasanOrani);
            s.Cell(r, 7).Value = $"{c.UlasanSayisi} / {c.OgrenciSayisi}";
        }

        r += 2;
        s.Cell(r, 1).Value = "Öğrenci No";
        s.Cell(r, 2).Value = "Ad Soyad";
        s.Cell(r, 3).Value = "Puan";
        s.Cell(r, 4).Value = "Harf";
        for (var i = 0; i < a.Ciktilar.Count; i++)
        {
            s.Cell(r, 5 + i).Value = $"{a.Ciktilar[i].Kod} %";
        }

        RaporYardimcisi.BaslikSatiri(s.Row(r), 4 + a.Ciktilar.Count);
        foreach (var o in a.Ogrenciler)
        {
            r++;
            RaporYardimcisi.MetinYaz(s.Cell(r, 1), o.OgrenciNo);
            s.Cell(r, 2).Value = o.AdSoyad;
            s.Cell(r, 3).Value = o.DuzeltilmisPuan;
            s.Cell(r, 4).Value = o.Harf;
            for (var i = 0; i < a.Ciktilar.Count; i++)
            {
                s.Cell(r, 5 + i).Value = o.SoruPuanlari is null ? "Soru puanı yok" : Deger(o.CiktiBasarilari.GetValueOrDefault(a.Ciktilar[i].Id));
            }
        }

        s.Columns().AdjustToContents();
        s.Column(2).Width = Math.Min(s.Column(2).Width, 60);
        s.Column(2).Style.Alignment.WrapText = true;
    }

    private static XLCellValue Deger(decimal? d) => d is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : Yok;
}
