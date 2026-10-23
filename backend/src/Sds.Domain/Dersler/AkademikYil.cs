using System.Globalization;
using System.Text.RegularExpressions;

namespace Sds.Domain.Dersler;

/// <summary>"2026-2027" biçimindeki akademik yıl; başlangıç yılıyla temsil edilir.</summary>
public readonly partial record struct AkademikYil(int BaslangicYili) : IComparable<AkademikYil>
{
    public const int EnErkenYil = 1900;

    public static bool GecerliMi(string? metin) => Coz(metin) is not null;

    public static AkademikYil Ayristir(string? metin) =>
        Coz(metin) ?? throw new IsKuraliHatasi($"Akademik yıl \"{metin?.Trim()}\" geçersiz. Örnek biçim: 2026-2027.");

    public AkademikYil Onceki() => new(BaslangicYili - 1);

    public AkademikYil Sonraki() => new(BaslangicYili + 1);

    public int CompareTo(AkademikYil other) => BaslangicYili.CompareTo(other.BaslangicYili);

    public override string ToString() => $"{BaslangicYili}-{BaslangicYili + 1}";

    private static AkademikYil? Coz(string? metin)
    {
        var eslesme = YilDeseni().Match(metin?.Trim() ?? string.Empty);
        if (!eslesme.Success)
        {
            return null;
        }

        var bas = int.Parse(eslesme.Groups[1].Value, CultureInfo.InvariantCulture);
        var son = int.Parse(eslesme.Groups[2].Value, CultureInfo.InvariantCulture);
        return son == bas + 1 && bas >= EnErkenYil ? new AkademikYil(bas) : null;
    }

    [GeneratedRegex(@"^(\d{4})-(\d{4})$")]
    private static partial Regex YilDeseni();
}
