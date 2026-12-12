using ClosedXML.Excel;
using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;

namespace Sds.Infrastructure.Raporlar;

/// <summary>Yalnız İyi / Orta / Kötü kağıtları içeren ayrı Excel (GEREKSINIMLER-v2 §6); TF-BM-SBA-01'in "İOK Kağıt" sayfasıyla aynı.</summary>
public class IokKagitRaporu : IRaporOlusturucu<IokKagitVerisi>
{
    public RaporDosyasi Olustur(IokKagitVerisi veri)
    {
        var tur = DersSilmeKurali.SinavTuruAdi(veri.Form.Genel.SinavTuru);
        using var kitap = new XLWorkbook();
        SinavFormuRaporu.Iok(kitap.AddWorksheet(SinavFormuRaporu.IokSayfasi), veri.Form, tur);
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return new RaporDosyasi(
            $"{RaporYardimcisi.DosyaAdiParcasi(veri.Form.Genel.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(tur)}_IOK_Kagitlar.xlsx",
            RaporDosyasi.ExcelTuru,
            akis.ToArray());
    }
}
