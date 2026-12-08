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

    /// <summary>
    /// Okunamayan haneli optik numarası (örn. <c>"2433120 5"</c>) listedeki numarayla, okunamayan haneler joker sayılınca tutuyor mu:
    /// aynı uzunluk, okunan hanelerin hepsi aynı. Tutuyorsa ilk okunamayan hanenin 0 tabanlı yeri; değilse <c>null</c>.
    /// </summary>
    public static int? JokerHane(string optikNo, string listeNo)
    {
        if (optikNo.Length != listeNo.Length || !OgrenciNoKurali.OkunamayanHaneliMi(optikNo) || !OgrenciNoKurali.GecerliMi(listeNo))
        {
            return null;
        }

        int? ilk = null;
        for (var i = 0; i < optikNo.Length; i++)
        {
            if (OgrenciNoKurali.OkunamayanHaneMi(optikNo[i]))
            {
                ilk ??= i;
            }
            else if (optikNo[i] != listeNo[i])
            {
                return null;
            }
        }

        return ilk;
    }
}
