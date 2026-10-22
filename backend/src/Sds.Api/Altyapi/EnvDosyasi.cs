namespace Sds.Api.Altyapi;

/// <summary>
/// Yerel geliştirmede kök dizindeki <c>.env</c> dosyasını ortam değişkenlerine yükler.
/// Zaten tanımlı değişkenlerin üzerine yazmaz (Docker/CI ortam değişkenleri önceliklidir).
/// </summary>
public static class EnvDosyasi
{
    public static void Yukle(string baslangicDizini)
    {
        var yol = Bul(baslangicDizini);
        if (yol is null)
        {
            return;
        }

        foreach (var hamSatir in File.ReadAllLines(yol))
        {
            var satir = hamSatir.Trim();
            if (satir.Length == 0 || satir.StartsWith('#'))
            {
                continue;
            }

            var esittir = satir.IndexOf('=');
            if (esittir <= 0)
            {
                continue;
            }

            var anahtar = satir[..esittir].Trim();
            var deger = satir[(esittir + 1)..].Trim().Trim('"');
            if (Environment.GetEnvironmentVariable(anahtar) is null)
            {
                Environment.SetEnvironmentVariable(anahtar, deger);
            }
        }
    }

    private static string? Bul(string dizin)
    {
        for (var d = new DirectoryInfo(dizin); d is not null; d = d.Parent)
        {
            var aday = Path.Combine(d.FullName, ".env");
            if (File.Exists(aday))
            {
                return aday;
            }
        }

        return null;
    }
}
