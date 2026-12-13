using System.Text.RegularExpressions;
using Sds.Domain;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Sinavlar;

namespace Sds.Application.YapayZeka;

/// <summary>
/// Model yanıtlarının denetimi: aralık dışı numaralar, geçersiz şık eşlemeleri ve tekrarlar atılır. Böylece önizlemede yalnız
/// uygulanabilir öneriler görünür; öğretim elemanı yine de her birini onaylar.
/// </summary>
public static partial class OneriTemizleyici
{
    /// <summary>Kitapçığın her sorusu için en fazla bir öneri (ilk gelen); A numarası bir kez kullanılabilir.</summary>
    public static IReadOnlyList<SoruEslemeOnerisi> Esleme(IEnumerable<SoruEslemeOnerisi> oneriler, int soruSayisi)
    {
        var sonuc = new List<SoruEslemeOnerisi>();
        var kullanilan = new HashSet<int>();
        foreach (var o in oneriler)
        {
            if (o.KitapcikSoruNo < 1 || o.KitapcikSoruNo > soruSayisi || sonuc.Any(s => s.KitapcikSoruNo == o.KitapcikSoruNo))
            {
                continue;
            }

            int? a = o.ASoruNo is { } x && x >= 1 && x <= soruSayisi && kullanilan.Add(x) ? x : null;
            sonuc.Add(new SoruEslemeOnerisi(o.KitapcikSoruNo, a, SikEslemesi(o.SikEslemesi), Kisa(o.Gerekce)));
        }

        return sonuc.OrderBy(s => s.KitapcikSoruNo).ToList();
    }

    /// <summary>
    /// Soru başına bir öneri; çıktılar 1..<paramref name="ciktiSayisi"/> sırasıyla, ikincil birincilden farklı olmalı.
    /// Çıktısız öneri (geçersiz numara ya da "ilişkisi yok") gerekçesiyle kalır; arayüz onu matrise eklemez.
    /// </summary>
    public static IReadOnlyList<SoruCiktiOnerisi> Cikti(IEnumerable<SoruCiktiOnerisi> oneriler, int soruSayisi, int ciktiSayisi)
    {
        bool Gecerli(int? c) => c is { } x && x >= 1 && x <= ciktiSayisi;
        var sonuc = new List<SoruCiktiOnerisi>();
        foreach (var o in oneriler)
        {
            if (o.SoruNo < 1 || o.SoruNo > soruSayisi || sonuc.Any(s => s.SoruNo == o.SoruNo))
            {
                continue;
            }

            var birincil = Gecerli(o.Birincil) ? o.Birincil : null;
            var ikincil = Gecerli(o.Ikincil) && o.Ikincil != birincil ? o.Ikincil : null;
            if (birincil is null && ikincil is not null)
            {
                (birincil, ikincil) = (ikincil, null);
            }

            sonuc.Add(new SoruCiktiOnerisi(o.SoruNo, birincil, ikincil, Kisa(o.Gerekce)));
        }

        return sonuc.OrderBy(s => s.SoruNo).ToList();
    }

    /// <summary>Değerlendirme metni: satır sonları sadeleşir, en fazla <see cref="Sinav.DegerlendirmeEnUzun"/> karakter.</summary>
    public static string Metin(string? metin)
    {
        var temiz = FazlaBosSatir().Replace((metin ?? string.Empty).Replace("\r\n", "\n").Trim(), "\n\n");
        if (temiz.Length == 0)
        {
            throw new YapayZekaHatasi("Yapay zeka boş bir metin döndürdü. Yeniden deneyin ya da metni kendiniz yazın.");
        }

        return temiz.Length > Sinav.DegerlendirmeEnUzun ? temiz[..Sinav.DegerlendirmeEnUzun] : temiz;
    }

    private static string? SikEslemesi(string? esleme)
    {
        try
        {
            return SikEslemeKurali.Denetle("B", [esleme], 1)[0];
        }
        catch (IsKuraliHatasi)
        {
            return null;
        }
    }

    private static string? Kisa(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim() is var t && t.Length > 300 ? t[..300] : metin.Trim();

    [GeneratedRegex("\n{3,}")]
    private static partial Regex FazlaBosSatir();
}
