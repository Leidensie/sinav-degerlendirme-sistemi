using ClosedXML.Excel;
using Sds.Application.Puanlama;
using Sds.Application.Raporlama;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Not düzenleme tablosunun Excel'i (GEREKSINIMLER §7.4 "Excel'e Aktar"): her ek not kalemi ayrı sütun, elle düzeltilen puanlar
/// açıklamalı, girmeyenler "-"; altta özet istatistikler.
/// </summary>
public class NotTablosuRaporu : IRaporOlusturucu<NotTablosuRaporVerisi>
{
    private const string Girmedi = "-";

    public RaporDosyasi Olustur(NotTablosuRaporVerisi veri)
    {
        var t = veri.Tablo;
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Notlar");

        s.Cell(1, 1).Value = $"{veri.DersKodu} – {veri.DersAdi}";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 13;
        s.Cell(2, 1).Value = $"{veri.SinavTuru} sınavı · Maksimum puan {t.MaksPuan:0.##}";

        var basliklar = new List<string> { "Sıra", "Öğrenci No", "Ad Soyad", "Kitapçık", "Ham Puan" };
        basliklar.AddRange(t.Kalemler.Select(KalemBasligi));
        basliklar.AddRange(["Düzeltilmiş Puan", "Harf Notu", "Durum", "Açıklama"]);
        const int baslikSatiri = 4;
        for (var i = 0; i < basliklar.Count; i++)
        {
            s.Cell(baslikSatiri, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(baslikSatiri), basliklar.Count);

        var r = baslikSatiri;
        foreach (var o in t.Ogrenciler)
        {
            r++;
            var girdi = o.Girdi;
            var c = 1;
            s.Cell(r, c++).Value = r - baslikSatiri;
            RaporYardimcisi.MetinYaz(s.Cell(r, c++), o.OgrenciNo);
            s.Cell(r, c++).Value = o.AdSoyad;
            s.Cell(r, c++).Value = o.Kitapcik ?? string.Empty;
            PuanYaz(s.Cell(r, c++), girdi && o.HamPuan != SinavOgrencisi.GirmediPuani ? o.HamPuan : null);
            foreach (var k in t.Kalemler)
            {
                var deger = o.Kalemler.GetValueOrDefault(k.Id);
                if (deger is { } d)
                {
                    s.Cell(r, c).Value = d;
                }

                c++;
            }

            PuanYaz(s.Cell(r, c++), girdi ? o.DuzeltilmisPuan : null);
            s.Cell(r, c++).Value = o.Harf ?? Girmedi;
            s.Cell(r, c++).Value = o.Durum switch
            {
                _ when o.ElleGirdi => "Girdi (elle)",
                OgrenciDurumu.Girdi => "Girdi",
                OgrenciDurumu.Girmedi => "Girmedi",
                _ => "Göz ardı",
            };
            s.Cell(r, c).Value = Aciklama(o);
        }

        r += 2;
        OzetYaz(s, r, t.Ozet);
        s.Cell(r + 9, 2).Value = $"Harf notu şeması: {t.HarfSemasi.Ad} (sürüm {t.HarfSemasi.Surum})";

        s.Columns().AdjustToContents();
        s.Column(basliklar.Count).Width = Math.Min(s.Column(basliklar.Count).Width, 60);
        s.SheetView.FreezeRows(baslikSatiri);
        return RaporYardimcisi.Kaydet(
            kitap, $"{RaporYardimcisi.DosyaAdiParcasi(veri.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(veri.SinavTuru)}_Notlar.xlsx");
    }

    public static string KalemBasligi(EkNotKalemiDto k) =>
        k.Tur == EkNotTuru.AgirlikliNot ? $"{k.Ad} (%{k.Agirlik:0.##})" : $"{k.Ad} (ek puan)";

    private static void PuanYaz(IXLCell hucre, decimal? puan)
    {
        if (puan is { } p)
        {
            hucre.Value = p;
        }
        else
        {
            hucre.Value = Girmedi;
            hucre.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
    }

    private static string Aciklama(NotSatiriDto o)
    {
        var notlar = new List<string>();
        if (o.ElleGirdi)
        {
            notlar.Add("Optik kaydı yok; puan elle girildi");
        }

        if (o.HamElle && !o.ElleGirdi)
        {
            notlar.Add($"Ham puan elle girildi (hesaplanan {o.HesaplananHam:0.##})");
        }

        if (o.DuzeltilmisElle && !o.ElleGirdi)
        {
            notlar.Add($"Düzeltilmiş puan elle girildi (hesaplanan {o.HesaplananDuzeltilmis:0.##})");
        }

        return string.Join("; ", notlar);
    }

    private static void OzetYaz(IXLWorksheet s, int r, OzetIstatistik o)
    {
        s.Cell(r, 2).Value = "Özet";
        s.Cell(r, 2).Style.Font.Bold = true;
        (string Ad, decimal? Deger)[] satirlar =
        [
            ("Toplam öğrenci", o.Toplam),
            ("Sınava giren", o.Giren),
            ("Ortalama", Iki(o.Ortalama)),
            ("Medyan", Iki(o.Medyan)),
            ("Standart sapma", Iki(o.StdSapma)),
            ("En yüksek", o.EnYuksek),
            ("En düşük", o.EnDusuk),
        ];
        foreach (var (ad, deger) in satirlar)
        {
            r++;
            s.Cell(r, 2).Value = ad;
            if (deger is { } d)
            {
                s.Cell(r, 3).Value = d;
                s.Cell(r, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            }
            else
            {
                s.Cell(r, 3).Value = Girmedi;
            }
        }
    }

    private static decimal? Iki(decimal? deger) => deger is { } d ? Math.Round(d, 2, MidpointRounding.AwayFromZero) : null;
}
