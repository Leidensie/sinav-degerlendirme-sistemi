using System.Globalization;
using ClosedXML.Excel;
using Sds.Application.Ortak;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>Excel okuyucularının ortak parçaları: dosyayı açma, hücreyi metin/sayı olarak okuma, başlık satırı arama.</summary>
internal static class ExcelOkuma
{
    public const string AcilamadiMesaji =
        "Dosya okunamadı. Lütfen .xlsx biçiminde bir Excel dosyası yükleyin (eski .xls biçimi desteklenmez).";

    public static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Sınava girmediğini belirten işaretler (normalleştirilmiş). Boş ya da yalnızca "-" de girmedi sayılır.</summary>
    private static readonly HashSet<string> GirmediIsaretleri = ["G", "GR", "GIRMEDI", "GM"];

    /// <returns>Dosya geçerli bir .xlsx değilse <c>null</c>.</returns>
    public static async Task<XLWorkbook?> AcAsync(Stream dosya, CancellationToken ct)
    {
        var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek, ct);
        bellek.Position = 0;
        try
        {
            return new XLWorkbook(bellek);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null;
        }
    }

    /// <summary>
    /// Hücreyi metin olarak okur. Tam sayılar bilimsel gösterime dönmez; "000000000" gibi sıfır biçimli
    /// sayılarda baştaki sıfırlar korunur.
    /// </summary>
    public static string Metin(IXLCell hucre)
    {
        var deger = hucre.Value;
        return deger.Type switch
        {
            XLDataType.Text => deger.GetText(),
            XLDataType.Number => SayiMetni(deger.GetNumber(), hucre.Style.NumberFormat.Format),
            XLDataType.Boolean => deger.GetBoolean() ? "DOĞRU" : "YANLIŞ",
            XLDataType.DateTime => deger.GetDateTime().ToString("dd.MM.yyyy", Turkce),
            XLDataType.TimeSpan => deger.GetTimeSpan().ToString(),
            _ => string.Empty,
        };
    }

    private static string SayiMetni(double sayi, string bicim)
    {
        if (sayi != Math.Floor(sayi) || Math.Abs(sayi) >= 1e15)
        {
            return sayi.ToString(CultureInfo.InvariantCulture);
        }

        var metin = ((long)sayi).ToString(CultureInfo.InvariantCulture);
        return bicim.Length > metin.Length && bicim.All(c => c == '0') ? metin.PadLeft(bicim.Length, '0') : metin;
    }

    /// <summary>Hücreyi sayı olarak okur. "72,5" ve "72.5" kabul edilir; boş hücre ve girmedi işaretleri <c>null</c> döner.</summary>
    /// <returns>Hücre dolu ama sayı değilse <c>false</c>.</returns>
    public static bool SayiOku(IXLCell hucre, out decimal? sayi)
    {
        sayi = null;
        var deger = hucre.Value;
        switch (deger.Type)
        {
            case XLDataType.Blank:
                return true;
            case XLDataType.Number:
                sayi = (decimal)deger.GetNumber();
                return true;
            case XLDataType.Text:
                var metin = deger.GetText().Trim();
                var normal = BaslikMetni.Normallestir(metin);
                if (normal.Length == 0 || GirmediIsaretleri.Contains(normal))
                {
                    return true;
                }

                const NumberStyles stil = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
                if (decimal.TryParse(metin.Replace(',', '.'), stil, CultureInfo.InvariantCulture, out var okunan))
                {
                    sayi = okunan;
                    return true;
                }

                return false;
            default:
                return false;
        }
    }

    public static string SayiYaz(decimal sayi) => sayi.ToString("0.##", Turkce);

    /// <summary>Kitaptaki sayfaları sırayla dolaşır; ilk <paramref name="aranacakSatir"/> satırda koşulu sağlayan ilk satırı başlık kabul eder.</summary>
    public static BaslikSatiri? BaslikBul(XLWorkbook kitap, int aranacakSatir, Func<IReadOnlyDictionary<int, string>, bool> uygunMu)
    {
        foreach (var sayfa in kitap.Worksheets)
        {
            var sonSatir = sayfa.LastRowUsed()?.RowNumber() ?? 0;
            var sonSutun = sayfa.LastColumnUsed()?.ColumnNumber() ?? 0;
            for (var r = 1; r <= Math.Min(aranacakSatir, sonSatir); r++)
            {
                var ham = new Dictionary<int, string>();
                var normal = new Dictionary<int, string>();
                for (var c = 1; c <= sonSutun; c++)
                {
                    var metin = Metin(sayfa.Cell(r, c)).Trim();
                    if (metin.Length > 0)
                    {
                        ham[c] = metin;
                        normal[c] = BaslikMetni.Normallestir(metin);
                    }
                }

                if (normal.Count > 0 && uygunMu(normal))
                {
                    return new BaslikSatiri(sayfa, r, sonSatir, ham, normal);
                }
            }
        }

        return null;
    }

    /// <summary>Adları öncelik sırasıyla dener; ilk eşleşen sütunu döner.</summary>
    public static int? SutunBul(IReadOnlyDictionary<int, string> normalBasliklar, IEnumerable<string> adlar)
    {
        foreach (var ad in adlar)
        {
            foreach (var (sutun, baslik) in normalBasliklar.OrderBy(b => b.Key))
            {
                if (baslik == ad)
                {
                    return sutun;
                }
            }
        }

        return null;
    }
}

/// <param name="SonSatir">Sayfadaki son dolu satır.</param>
/// <param name="Basliklar">Sütun no → başlığın kendisi.</param>
/// <param name="NormalBasliklar">Sütun no → normalleştirilmiş başlık.</param>
internal sealed record BaslikSatiri(
    IXLWorksheet Sayfa,
    int Satir,
    int SonSatir,
    IReadOnlyDictionary<int, string> Basliklar,
    IReadOnlyDictionary<int, string> NormalBasliklar);
