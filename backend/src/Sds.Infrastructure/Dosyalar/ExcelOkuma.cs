using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using ExcelDataReader;
using Sds.Application.Ortak;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Excel okuyucularının ortak parçaları: dosyayı açma (.xlsx ClosedXML ile, eski .xls ExcelDataReader ile; ikisi de
/// <see cref="TabloSayfasi"/>'na yüklenir), hücreyi metin/sayı olarak okuma, başlık satırı arama.
/// </summary>
internal static class ExcelOkuma
{
    public const string AcilamadiMesaji =
        "Dosya okunamadı. Lütfen .xlsx veya .xls biçiminde bir Excel dosyası yükleyin.";

    public static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Sınava girmediğini belirten işaretler (normalleştirilmiş). Boş ya da yalnızca "-" de girmedi sayılır.</summary>
    private static readonly HashSet<string> GirmediIsaretleri = ["G", "GR", "GIRMEDI", "GM"];

    // .xls dosyalarındaki eski kod sayfaları (Windows-1254 vb.) için.
    static ExcelOkuma() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    /// <returns>Dosya geçerli bir .xlsx/.xls değilse <c>null</c>.</returns>
    public static async Task<IReadOnlyList<TabloSayfasi>?> AcAsync(Stream dosya, CancellationToken ct)
    {
        var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek, ct);
        var imza = bellek.GetBuffer()[..(int)Math.Min(8, bellek.Length)];
        bellek.Position = 0;
        try
        {
            return imza switch
            {
                [0x50, 0x4B, ..] => XlsxYukle(bellek), // zip: .xlsx
                [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1, ..] => XlsYukle(bellek), // OLE: .xls
                _ => null,
            };
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return null;
        }
    }

    private static List<TabloSayfasi> XlsxYukle(Stream akis)
    {
        using var kitap = new XLWorkbook(akis);
        var sayfalar = new List<TabloSayfasi>();
        foreach (var sayfa in kitap.Worksheets)
        {
            var sonSatir = sayfa.LastRowUsed()?.RowNumber() ?? 0;
            var sonSutun = sayfa.LastColumnUsed()?.ColumnNumber() ?? 0;
            var satirlar = new Hucre[sonSatir][];
            for (var r = 0; r < sonSatir; r++)
            {
                satirlar[r] = new Hucre[sonSutun];
                for (var c = 0; c < sonSutun; c++)
                {
                    var hucre = sayfa.Cell(r + 1, c + 1);
                    var deger = hucre.Value;
                    object? ham = deger.Type switch
                    {
                        XLDataType.Blank => null,
                        XLDataType.Text => deger.GetText(),
                        XLDataType.Number => deger.GetNumber(),
                        XLDataType.Boolean => deger.GetBoolean(),
                        XLDataType.DateTime => deger.GetDateTime(),
                        XLDataType.TimeSpan => deger.GetTimeSpan(),
                        _ => new HucreHatasi(deger.ToString(Turkce)),
                    };
                    satirlar[r][c] = new Hucre(ham, ham is double ? hucre.Style.NumberFormat.Format : string.Empty);
                }
            }

            sayfalar.Add(new TabloSayfasi(sayfa.Name, satirlar));
        }

        return sayfalar;
    }

    private static List<TabloSayfasi> XlsYukle(Stream akis)
    {
        using var okuyucu = ExcelReaderFactory.CreateBinaryReader(akis);
        var sayfalar = new List<TabloSayfasi>();
        do
        {
            var satirlar = new List<Hucre[]>();
            while (okuyucu.Read())
            {
                var satir = new Hucre[okuyucu.FieldCount];
                for (var c = 0; c < satir.Length; c++)
                {
                    var deger = okuyucu.GetValue(c);
                    object? ham = deger switch
                    {
                        string { Length: 0 } => null,
                        int or long or float or decimal or short or byte => Convert.ToDouble(deger, CultureInfo.InvariantCulture),
                        _ => deger,
                    };
                    satir[c] = new Hucre(ham, ham is double ? okuyucu.GetNumberFormatString(c) ?? string.Empty : string.Empty);
                }

                satirlar.Add(satir);
            }

            // Biçimlendirilmiş ama boş satırlar sonda kalabilir; .xlsx'teki "son dolu satır" ile aynı davranış için kırpılır.
            while (satirlar.Count > 0 && satirlar[^1].All(h => h.Deger is null))
            {
                satirlar.RemoveAt(satirlar.Count - 1);
            }

            sayfalar.Add(new TabloSayfasi(okuyucu.Name, satirlar.ToArray()));
        }
        while (okuyucu.NextResult());

        return sayfalar;
    }

    /// <summary>
    /// Hücreyi metin olarak okur. Tam sayılar bilimsel gösterime dönmez; "000000000" gibi sıfır biçimli
    /// sayılarda baştaki sıfırlar korunur.
    /// </summary>
    public static string Metin(Hucre hucre) => hucre.Deger switch
    {
        null => string.Empty,
        string s => s,
        double d => SayiMetni(d, hucre.Bicim),
        bool b => b ? "DOĞRU" : "YANLIŞ",
        DateTime t => t.ToString("dd.MM.yyyy", Turkce),
        HucreHatasi h => h.Kod,
        var diger => Convert.ToString(diger, Turkce) ?? string.Empty,
    };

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
    public static bool SayiOku(Hucre hucre, out decimal? sayi)
    {
        sayi = null;
        switch (hucre.Deger)
        {
            case null:
                return true;
            case double d:
                sayi = (decimal)d;
                return true;
            case string s:
                var metin = s.Trim();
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

    /// <summary>1 tabanlı sütun numarasının Excel harfi (1 → A, 27 → AA).</summary>
    public static string SutunHarfi(int sutun)
    {
        var harf = string.Empty;
        for (; sutun > 0; sutun = (sutun - 1) / 26)
        {
            harf = (char)('A' + (sutun - 1) % 26) + harf;
        }

        return harf;
    }

    /// <summary>Sayfaları sırayla dolaşır; ilk <paramref name="aranacakSatir"/> satırda koşulu sağlayan ilk satırı başlık kabul eder.</summary>
    public static BaslikSatiri? BaslikBul(
        IReadOnlyList<TabloSayfasi> sayfalar, int aranacakSatir, Func<IReadOnlyDictionary<int, string>, bool> uygunMu)
    {
        foreach (var sayfa in sayfalar)
        {
            for (var r = 1; r <= Math.Min(aranacakSatir, sayfa.SonSatir); r++)
            {
                var ham = new Dictionary<int, string>();
                var normal = new Dictionary<int, string>();
                for (var c = 1; c <= sayfa.SonSutun; c++)
                {
                    var metin = Metin(sayfa[r, c]).Trim();
                    if (metin.Length > 0)
                    {
                        ham[c] = metin;
                        normal[c] = BaslikMetni.Normallestir(metin);
                    }
                }

                if (normal.Count > 0 && uygunMu(normal))
                {
                    return new BaslikSatiri(sayfa, r, ham, normal);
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

/// <param name="Deger">null, string, double, bool, DateTime, TimeSpan ya da <see cref="HucreHatasi"/>.</param>
/// <param name="Bicim">Sayı hücresinin biçim dizesi (örn. "000000000"); diğerlerinde boş.</param>
internal readonly record struct Hucre(object? Deger, string Bicim);

/// <summary>Formül hatası içeren hücre (#DEĞER!, #SAYI/0! ...).</summary>
internal sealed record HucreHatasi(string Kod);

/// <summary>Excel sayfasının biçimden bağımsız kopyası. İndisler 1 tabanlıdır; aralık dışı hücre boştur.</summary>
internal sealed class TabloSayfasi(string ad, Hucre[][] satirlar)
{
    public string Ad { get; } = ad;
    public int SonSatir { get; } = satirlar.Length;
    public int SonSutun { get; } = satirlar.Length == 0 ? 0 : satirlar.Max(s => s.Length);

    public Hucre this[int satir, int sutun] =>
        satir >= 1 && satir <= satirlar.Length && sutun >= 1 && sutun <= satirlar[satir - 1].Length
            ? satirlar[satir - 1][sutun - 1]
            : default;
}

/// <param name="Basliklar">Sütun no → başlığın kendisi.</param>
/// <param name="NormalBasliklar">Sütun no → normalleştirilmiş başlık.</param>
internal sealed record BaslikSatiri(
    TabloSayfasi Sayfa,
    int Satir,
    IReadOnlyDictionary<int, string> Basliklar,
    IReadOnlyDictionary<int, string> NormalBasliklar);
