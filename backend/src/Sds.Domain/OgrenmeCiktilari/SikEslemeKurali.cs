using Sds.Domain.Optik;

namespace Sds.Domain.OgrenmeCiktilari;

/// <summary>
/// Kitapçıklar arası şık eşlemesi (GEREKSINIMLER-v2 §8b). Bir sorunun eşlemesi, kitapçıktaki şıkların sırasıyla A kitapçığındaki
/// karşılıklarıdır: "CABD" → kitapçığın A şıkkı = A'nın C şıkkı, B → A, C → B, D → D. Boş eşleme "şıklar aynı sırada" demektir.
/// Puanlama her kitapçığın kendi anahtarıyla yapılır; eşleme yalnız şık dağılımını A adlarına çevirir.
/// </summary>
public static class SikEslemeKurali
{
    private const string Harfler = "ABCDE";

    /// <summary>Kitapçığın şık eşlemelerini denetler (soru sırasıyla); boş girdi boş eşleme olur. Harfler büyük harfe çevrilir.</summary>
    public static IReadOnlyList<string?> Denetle(string kitapcik, IReadOnlyList<string?> eslemeler, int soruSayisi)
    {
        if (eslemeler.Count != soruSayisi)
        {
            throw new IsKuraliHatasi($"{kitapcik} kitapçığının şık eşlemesi {soruSayisi} soru için girilmelidir.");
        }

        return eslemeler.Select((e, i) =>
        {
            var temiz = e?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(temiz))
            {
                return null;
            }

            var beklenen = temiz.Length is >= 2 and <= 5 ? Harfler[..temiz.Length] : null;
            if (beklenen is null || !temiz.Order().SequenceEqual(beklenen))
            {
                throw new IsKuraliHatasi(
                    $"{kitapcik} kitapçığının {i + 1}. sorusunun şık eşlemesi ({e}) geçersiz. İlk şıklardan başlayarak her şık bir kez yazılmalıdır (örn. CABD).");
            }

            return temiz;
        }).ToList();
    }

    /// <summary>Kitapçıktaki şıkkın A kitapçığındaki adı; eşleme yoksa, boş cevapta ya da eşlemede olmayan şıkta aynısı.</summary>
    public static char Cevir(char sik, string? esleme)
    {
        if (esleme is null || sik == CevapKurali.Bos)
        {
            return sik;
        }

        var i = sik - 'A';
        return i >= 0 && i < esleme.Length ? esleme[i] : sik;
    }

    /// <summary>Doğru şıkları ("AD") A adlarına çevirip sıralar.</summary>
    public static string CevirSiklar(string siklar, string? esleme) =>
        esleme is null ? siklar : new string(siklar.Select(s => Cevir(s, esleme)).Order().ToArray());
}
