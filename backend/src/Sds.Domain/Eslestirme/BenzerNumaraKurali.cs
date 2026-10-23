using Sds.Domain.Ogrenciler;

namespace Sds.Domain.Eslestirme;

/// <summary>
/// Benzer numara (GEREKSINIMLER §7.3): aynı uzunlukta, yalnızca rakamdan oluşan ve tek hanesi farklı iki numara
/// (örn. <c>003311079</c> ↔ <c>203311079</c>). Geçici numaralar (<c>BOS-01</c>) hiçbir numaraya benzemez.
/// </summary>
public static class BenzerNumaraKurali
{
    /// <summary>Numaralar benzerse farklı olan hanenin 0 tabanlı yeri; değilse <c>null</c>.</summary>
    public static int? FarkliHane(string a, string b)
    {
        if (a.Length != b.Length || !OgrenciNoKurali.GecerliMi(a) || !OgrenciNoKurali.GecerliMi(b))
        {
            return null;
        }

        int? fark = null;
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] == b[i])
            {
                continue;
            }

            if (fark is not null)
            {
                return null;
            }

            fark = i;
        }

        return fark;
    }

    public static bool BenzerMi(string a, string b) => FarkliHane(a, b) is not null;
}
