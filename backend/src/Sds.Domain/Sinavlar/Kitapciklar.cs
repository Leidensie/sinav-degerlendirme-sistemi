namespace Sds.Domain.Sinavlar;

/// <summary>Kitapçık türleri: 1 = A, 2 = A,B, ... en fazla 4 (GEREKSINIMLER §7.2).</summary>
public static class Kitapciklar
{
    public const int EnFazla = 4;
    private const string Tumu = "ABCD";

    public static IReadOnlyList<string> Harfler(int sayi)
    {
        if (sayi is < 1 or > EnFazla)
        {
            throw new IsKuraliHatasi($"Kitapçık sayısı 1 ile {EnFazla} arasında olmalıdır.");
        }

        return Tumu[..sayi].Select(c => c.ToString()).ToList();
    }

    /// <summary>
    /// Kaydın puanlamada kullanılacak kitapçığı (karar verildi): sınav tek kitapçıklıysa her kayıt A sayılır;
    /// birden fazla kitapçık varsa hocanın seçtiği, yoksa optikteki değer (tanımlı kitapçıklardan biriyse); hiçbiri değilse <c>null</c>.
    /// </summary>
    public static string? Etkin(string? optikteki, string? secilen, int kitapcikSayisi)
    {
        if (kitapcikSayisi == 1)
        {
            return "A";
        }

        var harfler = Harfler(kitapcikSayisi);
        if (secilen is not null && harfler.Contains(secilen))
        {
            return secilen;
        }

        return optikteki is not null && harfler.Contains(optikteki) ? optikteki : null;
    }
}
