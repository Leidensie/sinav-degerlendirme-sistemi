using ClosedXML.Excel;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Açık uçlu sınavın doldurulacak puan şablonu (GEREKSINIMLER §7.6, §8): sınıf listesindeki öğrencilerle dolu
/// <c>OGRENCINO</c>, <c>ADSOYAD</c>, <c>S1..Sn</c>, <c>SINAVNOTU</c>. Soru sütunları doldurulursa SINAVNOTU boş bırakılabilir
/// (toplam soru puanlarından hesaplanır); yalnız SINAVNOTU doldurulursa çıktı analizi yapılamaz.
/// </summary>
public class PuanSablonu : IRaporOlusturucu<PuanSablonuVerisi>
{
    public RaporDosyasi Olustur(PuanSablonuVerisi veri)
    {
        using var kitap = new XLWorkbook();
        var s = kitap.AddWorksheet("Puanlar");
        var basliklar = new List<string> { "OGRENCINO", "ADSOYAD" };
        basliklar.AddRange(Enumerable.Range(1, veri.SoruSayisi).Select(i => $"S{i}"));
        basliklar.Add("SINAVNOTU");
        for (var c = 0; c < basliklar.Count; c++)
        {
            s.Cell(1, c + 1).Value = basliklar[c];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Count);
        for (var i = 0; i < veri.Ogrenciler.Count; i++)
        {
            RaporYardimcisi.MetinYaz(s.Cell(i + 2, 1), veri.Ogrenciler[i].OgrenciNo);
            s.Cell(i + 2, 2).Value = veri.Ogrenciler[i].AdSoyad;
        }

        s.Columns().AdjustToContents();
        s.SheetView.FreezeRows(1);
        return RaporYardimcisi.Kaydet(
            kitap, $"{RaporYardimcisi.DosyaAdiParcasi(veri.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(veri.SinavTuru)}_Puan_Sablonu.xlsx");
    }
}
