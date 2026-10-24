using ClosedXML.Excel;
using Sds.Application.Puanlama;
using Sds.Application.Raporlama;

namespace Sds.Infrastructure.Raporlar;

/// <summary>Ek not yükleme şablonu (GEREKSINIMLER §7.4): <c>OGRENCINO</c>, <c>ADSOYAD</c>, boş <c>SINAVNOTU</c>; tablodaki öğrencilerle dolu.</summary>
public class EkNotSablonu : IRaporOlusturucu<EkNotSablonuVerisi>
{
    public RaporDosyasi Olustur(EkNotSablonuVerisi veri)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Ek Not");
        s.Cell(1, 1).Value = "OGRENCINO";
        s.Cell(1, 2).Value = "ADSOYAD";
        s.Cell(1, 3).Value = "SINAVNOTU";
        RaporYardimcisi.BaslikSatiri(s.Row(1), 3);
        for (var i = 0; i < veri.Ogrenciler.Count; i++)
        {
            RaporYardimcisi.MetinYaz(s.Cell(i + 2, 1), veri.Ogrenciler[i].OgrenciNo);
            s.Cell(i + 2, 2).Value = veri.Ogrenciler[i].AdSoyad;
        }

        s.Columns().AdjustToContents();
        return RaporYardimcisi.Kaydet(
            kitap, $"{RaporYardimcisi.DosyaAdiParcasi(veri.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(veri.SinavTuru)}_Ek_Not_Sablonu.xlsx");
    }
}
