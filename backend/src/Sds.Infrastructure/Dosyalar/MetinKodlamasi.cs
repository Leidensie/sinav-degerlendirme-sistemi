using System.Text;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Metin dosyasının kodlamasını algılar: BOM varsa ona göre (UTF-8/UTF-16), yoksa geçerli UTF-8 ise UTF-8,
/// değilse Windows-1254 (Türkçe). Optik okuyucu yazılımları genelde 1254, elle düzenlenen dosyalar UTF-8 üretir.
/// </summary>
public static class MetinKodlamasi
{
    private static readonly UTF8Encoding KatiUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    static MetinKodlamasi() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static (string Metin, string Kodlama) Coz(byte[] bayt)
    {
        if (bayt is [0xEF, 0xBB, 0xBF, ..])
        {
            return (Encoding.UTF8.GetString(bayt, 3, bayt.Length - 3), "UTF-8 (BOM)");
        }

        if (bayt is [0xFF, 0xFE, ..])
        {
            return (Encoding.Unicode.GetString(bayt, 2, bayt.Length - 2), "UTF-16 LE");
        }

        if (bayt is [0xFE, 0xFF, ..])
        {
            return (Encoding.BigEndianUnicode.GetString(bayt, 2, bayt.Length - 2), "UTF-16 BE");
        }

        try
        {
            return (KatiUtf8.GetString(bayt), "UTF-8");
        }
        catch (DecoderFallbackException)
        {
            return (Encoding.GetEncoding(1254).GetString(bayt), "Windows-1254");
        }
    }
}
