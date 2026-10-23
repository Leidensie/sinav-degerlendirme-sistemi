using System.Globalization;
using System.Text.RegularExpressions;

namespace Sds.Domain.Dersler;

/// <summary>Ders kodu: Türkçe kurallarla büyük harfe çevrilir, boşluklar sadeleşir. Harf, rakam, boşluk ve "-" içerebilir.</summary>
public static partial class DersKodu
{
    public const int EnKisa = 2;
    public const int EnUzun = 20;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static string Normallestir(string? kod) =>
        Bosluklar().Replace(kod?.Trim() ?? string.Empty, " ").ToUpper(Turkce);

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
