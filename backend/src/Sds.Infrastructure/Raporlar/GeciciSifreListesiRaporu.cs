using ClosedXML.Excel;
using Sds.Application.DersAktarimi;
using Sds.Application.Raporlama;

namespace Sds.Infrastructure.Raporlar;

/// <summary>Ders verisi aktarımında açılan hesapların geçici şifre listesi (GEREKSINIMLER-v2 §2). Yalnız bir kez üretilir, saklanmaz.</summary>
public class GeciciSifreListesiRaporu : IGeciciSifreListesi
{
    public RaporDosyasi Olustur(string bolumAdi, DateTimeOffset tarih, IReadOnlyList<GeciciSifreSatiri> satirlar)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Geçici Şifreler");
        s.Cell(1, 1).Value = $"{bolumAdi} – açılan hesaplar ({tarih.ToOffset(TimeSpan.FromHours(3)):dd.MM.yyyy HH:mm})";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(2, 1).Value = "Şifreler yalnız bu dosyada var ve ilk girişte değiştirilmek zorunda. Dosyayı kişilere ilettikten sonra silin.";
        s.Cell(2, 1).Style.Font.FontColor = XLColor.DarkRed;

        string[] basliklar = ["Ad Soyad", "E-posta", "Personel No", "Rol", "Geçici Şifre"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(4, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(4), basliklar.Length);
        for (var r = 0; r < satirlar.Count; r++)
        {
            var x = satirlar[r];
            s.Cell(r + 5, 1).Value = x.AdSoyad;
            s.Cell(r + 5, 2).Value = x.Eposta;
            RaporYardimcisi.MetinYaz(s.Cell(r + 5, 3), x.PersonelNo);
            s.Cell(r + 5, 4).Value = x.Roller;
            RaporYardimcisi.MetinYaz(s.Cell(r + 5, 5), x.GeciciSifre);
            s.Cell(r + 5, 5).Style.Font.FontName = "Consolas";
        }

        s.Columns(1, 5).AdjustToContents(4, 4 + satirlar.Count);
        return RaporYardimcisi.Kaydet(kitap, $"Gecici_Sifreler_{tarih.ToOffset(TimeSpan.FromHours(3)):yyyyMMdd_HHmm}.xlsx");
    }
}
