using ClosedXML.Excel;

namespace Sds.UnitTests.Sahte;

public static class ExcelYardimcisi
{
    /// <summary>Bellekte .xlsx üretir. Satırlar 1'den başlar; <c>null</c> hücre boş bırakılır.</summary>
    public static MemoryStream Olustur(params object?[][] satirlar) =>
        Olustur(kitap => SatirlariYaz(kitap.AddWorksheet("Liste"), satirlar));

    public static MemoryStream Olustur(Action<XLWorkbook> hazirla)
    {
        using var kitap = new XLWorkbook();
        hazirla(kitap);
        var akis = new MemoryStream();
        kitap.SaveAs(akis);
        akis.Position = 0;
        return akis;
    }

    public static void SatirlariYaz(IXLWorksheet sayfa, params object?[][] satirlar)
    {
        for (var r = 0; r < satirlar.Length; r++)
        {
            for (var c = 0; c < satirlar[r].Length; c++)
            {
                var hucre = sayfa.Cell(r + 1, c + 1);
                switch (satirlar[r][c])
                {
                    case null:
                        break;
                    case string s:
                        hucre.SetValue(s);
                        break;
                    case int i:
                        hucre.SetValue(i);
                        break;
                    case double d:
                        hucre.SetValue(d);
                        break;
                    case decimal m:
                        hucre.SetValue(m);
                        break;
                    default:
                        throw new ArgumentException($"Desteklenmeyen hücre türü: {satirlar[r][c]!.GetType()}");
                }
            }
        }
    }
}
