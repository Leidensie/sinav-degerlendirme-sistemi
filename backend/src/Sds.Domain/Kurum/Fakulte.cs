namespace Sds.Domain.Kurum;

/// <summary>Fakülte. Sistemde şimdilik tek kayıt vardır; model birden çok fakülteye uygundur (GEREKSINIMLER-v2 §1).</summary>
public class Fakulte
{
    public const int AdEnUzun = 200;

    public Guid Id { get; private set; }
    public string Ad { get; private set; } = string.Empty;

    private Fakulte()
    {
    }

    public Fakulte(string ad, Guid? id = null)
    {
        Id = id ?? Guid.NewGuid();
        AdDegistir(ad);
    }

    public void AdDegistir(string ad) => Ad = KurumAdi.Dogrula(ad, "Fakülte", AdEnUzun);
}

/// <summary>Fakülteye bağlı bölüm. Bölüm başkanı, <see cref="Kullanicilar.Rol.BolumBaskani"/> rolü olan ve bu bölüme bağlı kullanıcıdır.</summary>
public class Bolum
{
    public const int AdEnUzun = 200;

    public Guid Id { get; private set; }
    public Guid FakulteId { get; private set; }
    public string Ad { get; private set; } = string.Empty;

    private Bolum()
    {
    }

    public Bolum(Guid fakulteId, string ad, Guid? id = null)
    {
        Id = id ?? Guid.NewGuid();
        FakulteId = fakulteId;
        AdDegistir(ad);
    }

    public void AdDegistir(string ad) => Ad = KurumAdi.Dogrula(ad, "Bölüm", AdEnUzun);
}

internal static class KurumAdi
{
    public static string Dogrula(string? ad, string tur, int enUzun)
    {
        var temiz = string.Join(' ', (ad ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (temiz.Length == 0)
        {
            throw new IsKuraliHatasi($"{tur} adı boş olamaz.");
        }

        return temiz.Length > enUzun ? throw new IsKuraliHatasi($"{tur} adı en fazla {enUzun} karakter olabilir.") : temiz;
    }
}
