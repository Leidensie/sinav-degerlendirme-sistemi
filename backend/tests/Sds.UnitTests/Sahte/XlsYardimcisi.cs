using NPOI.HSSF.UserModel;

namespace Sds.UnitTests.Sahte;

/// <summary>Bellekte eski biçim (.xls, Excel 97-2003) dosya üretir. Satırlar 1'den başlar; <c>null</c> hücre boş bırakılır.</summary>
public static class XlsYardimcisi
{
    /// <param name="sifirBicimliSutun">Bu sütundaki (1 tabanlı) sayılar "000000000" biçimiyle yazılır.</param>
    public static MemoryStream Olustur(object?[][] satirlar, int? sifirBicimliSutun = null, string sayfaAdi = "Liste")
    {
        var kitap = new HSSFWorkbook();
        var sayfa = kitap.CreateSheet(sayfaAdi);
        var sifirBicimi = kitap.CreateCellStyle();
        sifirBicimi.DataFormat = kitap.CreateDataFormat().GetFormat("000000000");

        for (var r = 0; r < satirlar.Length; r++)
        {
            if (satirlar[r].Length == 0)
            {
                continue;
            }

            var satir = sayfa.CreateRow(r);
            for (var c = 0; c < satirlar[r].Length; c++)
            {
                switch (satirlar[r][c])
                {
                    case null:
                        break;
                    case string s:
                        satir.CreateCell(c).SetCellValue(s);
                        break;
                    case int or double or long or decimal:
                        var hucre = satir.CreateCell(c);
                        hucre.SetCellValue(Convert.ToDouble(satirlar[r][c]));
                        if (sifirBicimliSutun == c + 1)
                        {
                            hucre.CellStyle = sifirBicimi;
                        }

                        break;
                    default:
                        throw new ArgumentException($"Desteklenmeyen hücre türü: {satirlar[r][c]!.GetType()}");
                }
            }
        }

        var akis = new MemoryStream();
        kitap.Write(akis, leaveOpen: true);
        akis.Position = 0;
        return akis;
    }
}
