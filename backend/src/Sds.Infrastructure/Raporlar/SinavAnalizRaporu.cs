using ClosedXML.Excel;
using Sds.Application.Analiz;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;
using Sds.Domain.Optik;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Sınav analizinin sade Excel'i (GEREKSINIMLER §9.1 "Excel İndir"): Özet, Sorular, Öğrenme Çıktıları. Resmi TF-BM-SBA-01 formu ayrı bir
/// oluşturucudur (Aşama 9). Değerler hesaplanmış olarak yazılır, formül kullanılmaz.
/// </summary>
public class SinavAnalizRaporu : IRaporOlusturucu<SinavAnalizRaporVerisi>
{
    private const string Yok = "-";

    public RaporDosyasi Olustur(SinavAnalizRaporVerisi veri)
    {
        var a = veri.Analiz;
        var tur = DersSilmeKurali.SinavTuruAdi(a.Genel.SinavTuru);
        using var kitap = new XLWorkbook();
        Ozet(kitap.AddWorksheet("Özet"), a, tur);
        Sorular(kitap.AddWorksheet("Sorular"), a);
        Ciktilar(kitap.AddWorksheet("Öğrenme Çıktıları"), a);
        return RaporYardimcisi.Kaydet(
            kitap, $"{RaporYardimcisi.DosyaAdiParcasi(a.Genel.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(tur)}_Analiz.xlsx");
    }

    private static void Ozet(IXLWorksheet s, SinavAnaliziDto a, string tur)
    {
        var g = a.Genel;
        s.Cell(1, 1).Value = $"{g.DersKodu} – {g.DersAdi}";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 13;
        s.Cell(2, 1).Value = $"{tur} sınavı · Sınav Başarı Analizi";

        (string Ad, XLCellValue Deger)[] satirlar =
        [
            ("Akademik yıl / dönem", $"{g.AkademikYil} {(g.Donem == Donem.Guz ? "Güz" : "Bahar")}"),
            ("Sınav tarihi", RaporYardimcisi.TarihYaz(g.SinavTarihi) ?? Yok),
            ("Sınav formatı", "Çoktan seçmeli"),
            ("Soru sayısı", g.SoruSayisi),
            ("Kitapçık sayısı", g.KitapcikSayisi),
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
            ($"Çıktıya ulaşma eşiği, %", a.Kurallar.CiktiEsigi),
            ("Soru analizine katılan", a.SoruAnaliziOgrenciSayisi),
        ];
        var r = 3;
        foreach (var (ad, deger) in satirlar)
        {
            r++;
            s.Cell(r, 1).Value = ad;
            s.Cell(r, 2).Value = deger;
            s.Cell(r, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }

        if (a.OptiksizGirenSayisi > 0)
        {
            r++;
            s.Cell(r, 1).Value = $"Not: {a.OptiksizGirenSayisi} öğrencinin puanı elle girildi; optik cevabı olmadığı için soru ve çıktı analizine katılmadı.";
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
        s.Column(1).Width = Math.Min(s.Column(1).Width, 40);
    }

    private static void Sorular(IXLWorksheet s, SinavAnaliziDto a)
    {
        var siklar = (CevapKurali.GecerliSiklar + CevapKurali.Bos).Select(c => c.ToString()).ToList();
        var basliklar = new List<string> { "Soru (A)", "Puan", "Çıktılar", "Doğru Sayısı", "Doğru %" };
        basliklar.AddRange(siklar.Select(c => c == CevapKurali.Bos.ToString() ? "Boş" : c));
        basliklar.Add("Doğru Şık (kitapçık)");
        for (var i = 0; i < basliklar.Count; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Count);
        var r = 1;
        foreach (var q in a.Sorular)
        {
            r++;
            var c = 1;
            s.Cell(r, c++).Value = q.SoruNo;
            s.Cell(r, c++).Value = q.Puan;
            s.Cell(r, c++).Value = string.Join(", ", q.Ciktilar);
            s.Cell(r, c++).Value = q.DogruSayisi;
            s.Cell(r, c++).Value = Deger(q.DogruOrani);
            foreach (var sik in siklar)
            {
                s.Cell(r, c++).Value = q.Siklar.Sum(k => k.Sayilar.GetValueOrDefault(sik));
            }

            s.Cell(r, c).Value = string.Join("; ", q.Siklar.Select(k => $"{k.Kitapcik}{k.KitapcikSoruNo}: {k.DogruSiklar}"));
        }

        s.Columns().AdjustToContents();
        s.SheetView.FreezeRows(1);
    }

    private static void Ciktilar(IXLWorksheet s, SinavAnaliziDto a)
    {
        string[] basliklar = ["Çıktı", "Açıklama", "Sorular (A)", "Toplam Puan", "Ortalama Başarı %", $"Ulaşan Öğrenci % (≥ %{a.Kurallar.CiktiEsigi:0.##})", "Ulaşan / Öğrenci"];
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
            s.Cell(r, 4).Value = c.ToplamPuan;
            s.Cell(r, 5).Value = c.Ortalama is null ? "Hesaplanamadı (soru bağlı değil)" : Deger(c.Ortalama);
            s.Cell(r, 6).Value = Deger(c.UlasanOrani);
            s.Cell(r, 7).Value = $"{c.UlasanSayisi} / {c.OgrenciSayisi}";
        }

        // Öğrenci çıktı başarıları (denetlenebilirlik için).
        r += 2;
        var baslikSatiri = r;
        s.Cell(r, 1).Value = "Öğrenci No";
        s.Cell(r, 2).Value = "Ad Soyad";
        s.Cell(r, 3).Value = "Kitapçık";
        s.Cell(r, 4).Value = "Puan";
        s.Cell(r, 5).Value = "Harf";
        for (var i = 0; i < a.Ciktilar.Count; i++)
        {
            s.Cell(r, 6 + i).Value = $"{a.Ciktilar[i].Kod} %";
        }

        RaporYardimcisi.BaslikSatiri(s.Row(r), 5 + a.Ciktilar.Count);
        foreach (var o in a.Ogrenciler)
        {
            r++;
            RaporYardimcisi.MetinYaz(s.Cell(r, 1), o.OgrenciNo);
            s.Cell(r, 2).Value = o.AdSoyad;
            s.Cell(r, 3).Value = o.Kitapcik ?? Yok;
            s.Cell(r, 4).Value = o.DuzeltilmisPuan;
            s.Cell(r, 5).Value = o.Harf;
            for (var i = 0; i < a.Ciktilar.Count; i++)
            {
                s.Cell(r, 6 + i).Value = o.Cevaplar is null ? "Optik yok" : Deger(o.CiktiBasarilari.GetValueOrDefault(a.Ciktilar[i].Id));
            }
        }

        s.Columns().AdjustToContents();
        s.Column(2).Width = Math.Min(s.Column(2).Width, 60);
        s.Column(2).Style.Alignment.WrapText = true;
        s.Cell(baslikSatiri, 1).Style.Font.Bold = true;
    }

    private static XLCellValue Deger(decimal? d) => d is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : Yok;
}
