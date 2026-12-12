using ClosedXML.Excel;
using Sds.Application.IslemKayitlari;
using Sds.Application.Raporlama;

namespace Sds.Infrastructure.Raporlar;

/// <summary>İşlem kayıtları Excel'i (GEREKSINIMLER-v2 §3): ekrandaki filtreyle, yeniden eskiye, Türkiye saatiyle.</summary>
public class IslemKayitlariRaporu : IRaporOlusturucu<IslemKayitlariExcelVerisi>
{
    private static readonly string[] Basliklar = ["Tarih", "Kullanıcı", "Rol", "İşlem Türü", "Ders", "Sınav", "Açıklama", "Ayrıntı"];

    public RaporDosyasi Olustur(IslemKayitlariExcelVerisi veri)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("İşlem Kayıtları");
        for (var i = 0; i < Basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = Basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), Basliklar.Length);
        var satir = 1;
        foreach (var k in veri.Kayitlar)
        {
            satir++;
            s.Cell(satir, 1).Value = k.Tarih.ToOffset(TimeSpan.FromHours(3)).DateTime;
            s.Cell(satir, 1).Style.DateFormat.Format = "dd.MM.yyyy HH:mm:ss";
            s.Cell(satir, 2).Value = k.KullaniciAdi;
            s.Cell(satir, 3).Value = k.Rol;
            s.Cell(satir, 4).Value = k.TurAdi;
            s.Cell(satir, 5).Value = k.DersEtiketi ?? string.Empty;
            s.Cell(satir, 6).Value = k.Sinav ?? string.Empty;
            s.Cell(satir, 7).Value = k.Aciklama;
            s.Cell(satir, 8).Value = k.Ayrinti ?? string.Empty;
        }

        s.Columns(1, 7).AdjustToContents();
        s.Column(7).Width = Math.Min(s.Column(7).Width, 80);
        s.Column(8).Width = 60;
        s.SheetView.FreezeRows(1);
        if (satir > 1)
        {
            s.Range(1, 1, satir, Basliklar.Length).SetAutoFilter();
        }

        var tarih = veri.Olusturma.ToOffset(TimeSpan.FromHours(3)).ToString("yyyyMMdd_HHmm", System.Globalization.CultureInfo.InvariantCulture);
        return RaporYardimcisi.Kaydet(kitap, $"Islem_Kayitlari_{tarih}.xlsx");
    }
}
