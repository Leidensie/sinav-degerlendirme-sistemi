using System.Text;
using System.Text.RegularExpressions;

namespace Sds.Domain.Dersler;

/// <summary>
/// Ders kodu: Türkçe harfler ASCII karşılığına iner (ı/i/İ → I, ş → S, ğ → G, ü → U, ö → O, ç → C) ve büyük harfe çevrilir,
/// boşluklar sadeleşir; böylece bil301, BİL301 ve BIL301 aynı koddur. Harf, rakam, boşluk ve "-" içerebilir (yalnız rakam da olur).
/// </summary>
public static partial class DersKodu
{
    public const int EnKisa = 2;
    public const int EnUzun = 20;

    public static string Normallestir(string? kod)
    {
        var sade = Bosluklar().Replace(kod?.Trim() ?? string.Empty, " ");
        var sb = new StringBuilder(sade.Length);
        foreach (var c in sade)
        {
            sb.Append(c switch
            {
                'ı' or 'i' or 'İ' or 'I' => 'I',
                'ş' or 'Ş' => 'S',
                'ğ' or 'Ğ' => 'G',
                'ü' or 'Ü' => 'U',
                'ö' or 'Ö' => 'O',
                'ç' or 'Ç' => 'C',
                _ => char.ToUpperInvariant(c),
            });
        }

        return sb.ToString();
    }

    /// <summary>Normalleştirilmiş kodu döner; geçersizse <see cref="IsKuraliHatasi"/>.</summary>
    public static string Dogrula(string? kod)
    {
        var normal = Normallestir(kod);
        if (normal.Length == 0)
        {
            throw new IsKuraliHatasi("Ders kodu boş olamaz.");
        }

        if (normal.Length is < EnKisa or > EnUzun)
        {
            throw new IsKuraliHatasi($"Ders kodu {EnKisa}–{EnUzun} karakter olmalıdır.");
        }

        if (!normal.All(c => char.IsLetterOrDigit(c) || c is ' ' or '-'))
        {
            throw new IsKuraliHatasi("Ders kodu yalnızca harf, rakam, boşluk ve \"-\" içerebilir.");
        }

        return normal;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Bosluklar();
}
