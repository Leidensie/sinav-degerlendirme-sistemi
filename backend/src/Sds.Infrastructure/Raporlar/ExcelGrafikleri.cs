using System.Globalization;
using System.Security;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Sütun grafiği; veri hücrelerdeki aralıklara bağlıdır (Excel'de düzenlenebilir). <see cref="Kategoriler"/> ve <see cref="Degerler"/>
/// önbellek olarak yazılır ki dosya hesaplanmadan da (önizleme, LibreOffice) doğru görünsün.
/// </summary>
/// <param name="KategoriAraligi">Örn. <c>'Liste'!$E$3:$H$3</c>.</param>
/// <param name="Baslangic">Sol üst köşe (0 tabanlı sütun, satır).</param>
/// <param name="Bitis">Sağ alt köşe (0 tabanlı sütun, satır; hariç).</param>
internal record SutunGrafigi(
    string Baslik,
    string SeriAdi,
    string KategoriAraligi,
    string DegerAraligi,
    IReadOnlyList<string> Kategoriler,
    IReadOnlyList<decimal?> Degerler,
    string? KategoriEkseni,
    string? DegerEkseni,
    (int Sutun, int Satir) Baslangic,
    (int Sutun, int Satir) Bitis);

/// <summary>
/// ClosedXML grafik yazamaz; kaydedilen dosyaya OpenXML SDK ile yerel Excel grafiği eklenir (resim değil, hücrelere bağlı).
/// </summary>
internal static class ExcelGrafikleri
{
    private const string Renk = "EAB308";

    public static byte[] Ekle(byte[] xlsx, string sayfaAdi, IReadOnlyList<SutunGrafigi> grafikler)
    {
        if (grafikler.Count == 0)
        {
            return xlsx;
        }

        using var akis = new MemoryStream();
        akis.Write(xlsx);
        using (var belge = SpreadsheetDocument.Open(akis, true))
        {
            var kitap = belge.WorkbookPart ?? throw new InvalidOperationException("Çalışma kitabı yok.");
            var sayfa = kitap.Workbook.Sheets?.Elements<Sheet>().FirstOrDefault(s => s.Name == sayfaAdi)
                ?? throw new InvalidOperationException($"'{sayfaAdi}' sayfası yok.");
            var sayfaParcasi = (WorksheetPart)kitap.GetPartById(sayfa.Id!);
            if (sayfaParcasi.DrawingsPart is not null)
            {
                throw new InvalidOperationException("Sayfada zaten çizim var.");
            }

            var cizim = sayfaParcasi.AddNewPart<DrawingsPart>();
            var capalar = new StringBuilder();
            for (var i = 0; i < grafikler.Count; i++)
            {
                var grafikParcasi = cizim.AddNewPart<ChartPart>();
                Yaz(grafikParcasi, GrafikXml(grafikler[i], i));
                capalar.Append(CapaXml(grafikler[i], cizim.GetIdOfPart(grafikParcasi), i + 2));
            }

            Yaz(cizim, $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <xdr:wsDr xmlns:xdr="http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" xmlns:c="http://schemas.openxmlformats.org/drawingml/2006/chart">{capalar}</xdr:wsDr>
                """);

            // <drawing> şemadaki yerine: legacyDrawing, tableParts, extLst vb.'den önce.
            var calismaSayfasi = sayfaParcasi.Worksheet;
            var ref_ = new Drawing { Id = sayfaParcasi.GetIdOfPart(cizim) };
            var sonraki = calismaSayfasi.ChildElements.FirstOrDefault(e => e is LegacyDrawing or LegacyDrawingHeaderFooter or Picture or OleObjects
                or Controls or WebPublishItems or TableParts or WorksheetExtensionList);
            if (sonraki is null)
            {
                calismaSayfasi.Append(ref_);
            }
            else
            {
                calismaSayfasi.InsertBefore(ref_, sonraki);
            }

            calismaSayfasi.Save();
        }

        return akis.ToArray();
    }

    private static void Yaz(OpenXmlPart parca, string xml)
    {
        using var veri = new MemoryStream(Encoding.UTF8.GetBytes(xml.TrimStart()));
        parca.FeedData(veri);
    }

    private static string X(string metin) => SecurityElement.Escape(metin);

    private static string Sayi(decimal d) => d.ToString(CultureInfo.InvariantCulture);

    private static string CapaXml(SutunGrafigi g, string iliskiId, int kimlik) => $"""
        <xdr:twoCellAnchor editAs="oneCell"><xdr:from><xdr:col>{g.Baslangic.Sutun}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>{g.Baslangic.Satir}</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>{g.Bitis.Sutun}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>{g.Bitis.Satir}</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to><xdr:graphicFrame macro=""><xdr:nvGraphicFramePr><xdr:cNvPr id="{kimlik}" name="{X(g.Baslik)}"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x="0" y="0"/><a:ext cx="0" cy="0"/></xdr:xfrm><a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/chart"><c:chart r:id="{iliskiId}"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>
        """;

    private static string Metin(string metin, int boyut, bool kalin) =>
        $"""<c:tx><c:rich><a:bodyPr/><a:lstStyle/><a:p><a:pPr><a:defRPr sz="{boyut}" b="{(kalin ? 1 : 0)}"/></a:pPr><a:r><a:rPr lang="tr-TR" sz="{boyut}" b="{(kalin ? 1 : 0)}"/><a:t>{X(metin)}</a:t></a:r></a:p></c:rich></c:tx><c:overlay val="0"/>""";

    private static string EksenBasligi(string? metin) => metin is null ? string.Empty : $"<c:title>{Metin(metin, 900, false)}</c:title>";

    private static string GrafikXml(SutunGrafigi g, int sira)
    {
        var kategoriEkseni = 1000 + (sira * 2);
        var degerEkseni = kategoriEkseni + 1;
        var kategoriler = string.Concat(g.Kategoriler.Select((k, i) => $"<c:pt idx=\"{i}\"><c:v>{X(k)}</c:v></c:pt>"));
        var degerler = string.Concat(g.Degerler.Select((d, i) => d is { } v ? $"<c:pt idx=\"{i}\"><c:v>{Sayi(v)}</c:v></c:pt>" : string.Empty));
        return $"""
            <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
            <c:chartSpace xmlns:c="http://schemas.openxmlformats.org/drawingml/2006/chart" xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><c:roundedCorners val="0"/><c:chart><c:title>{Metin(g.Baslik, 1100, true)}</c:title><c:autoTitleDeleted val="0"/><c:plotArea><c:layout/><c:barChart><c:barDir val="col"/><c:grouping val="clustered"/><c:varyColors val="0"/><c:ser><c:idx val="0"/><c:order val="0"/><c:tx><c:v>{X(g.SeriAdi)}</c:v></c:tx><c:spPr><a:solidFill><a:srgbClr val="{Renk}"/></a:solidFill></c:spPr><c:invertIfNegative val="0"/><c:dLbls><c:spPr><a:noFill/><a:ln><a:noFill/></a:ln></c:spPr><c:txPr><a:bodyPr/><a:lstStyle/><a:p><a:pPr><a:defRPr sz="800"/></a:pPr><a:endParaRPr lang="tr-TR"/></a:p></c:txPr><c:dLblPos val="outEnd"/><c:showLegendKey val="0"/><c:showVal val="1"/><c:showCatName val="0"/><c:showSerName val="0"/><c:showPercent val="0"/><c:showBubbleSize val="0"/></c:dLbls><c:cat><c:strRef><c:f>{X(g.KategoriAraligi)}</c:f><c:strCache><c:ptCount val="{g.Kategoriler.Count}"/>{kategoriler}</c:strCache></c:strRef></c:cat><c:val><c:numRef><c:f>{X(g.DegerAraligi)}</c:f><c:numCache><c:formatCode>General</c:formatCode><c:ptCount val="{g.Degerler.Count}"/>{degerler}</c:numCache></c:numRef></c:val></c:ser><c:gapWidth val="60"/><c:axId val="{kategoriEkseni}"/><c:axId val="{degerEkseni}"/></c:barChart><c:catAx><c:axId val="{kategoriEkseni}"/><c:scaling><c:orientation val="minMax"/></c:scaling><c:delete val="0"/><c:axPos val="b"/>{EksenBasligi(g.KategoriEkseni)}<c:numFmt formatCode="General" sourceLinked="0"/><c:majorTickMark val="out"/><c:minorTickMark val="none"/><c:tickLblPos val="nextTo"/><c:crossAx val="{degerEkseni}"/><c:crosses val="autoZero"/><c:auto val="1"/><c:lblAlgn val="ctr"/><c:lblOffset val="100"/><c:noMultiLvlLbl val="0"/></c:catAx><c:valAx><c:axId val="{degerEkseni}"/><c:scaling><c:orientation val="minMax"/><c:min val="0"/></c:scaling><c:delete val="0"/><c:axPos val="l"/><c:majorGridlines><c:spPr><a:ln w="6350"><a:solidFill><a:srgbClr val="D9D9D9"/></a:solidFill></a:ln></c:spPr></c:majorGridlines>{EksenBasligi(g.DegerEkseni)}<c:numFmt formatCode="General" sourceLinked="0"/><c:majorTickMark val="out"/><c:minorTickMark val="none"/><c:tickLblPos val="nextTo"/><c:crossAx val="{kategoriEkseni}"/><c:crosses val="autoZero"/><c:crossBetween val="between"/></c:valAx></c:plotArea><c:plotVisOnly val="1"/><c:dispBlanksAs val="gap"/></c:chart></c:chartSpace>
            """;
    }
}
