namespace Sds.Domain.Eslestirme;

/// <summary>Eşleştirmeye giren kayıt: optik kaydı ya da sınıf listesi öğrencisi.</summary>
public record EslestirmeAdayi(Guid Id, string OgrenciNo);

public record EslesmeCifti(Guid OptikId, Guid ListeId);

/// <summary>
/// Numaraya göre eşleştirme (GEREKSINIMLER §7.3). Saf fonksiyonlar; kimin eşleşmemiş olduğunu çağıran belirler.
/// </summary>
public static class EslestirmeKurali
{
    /// <summary>
    /// Numarası birebir aynı olan kayıtlar. Optikte aynı numara birden fazla kez geçiyorsa hangisinin doğru olduğu
    /// bilinemez; o numara otomatik eşleştirilmez, hoca elle seçer.
    /// </summary>
    public static IReadOnlyList<EslesmeCifti> TamEslesmeler(IEnumerable<EslestirmeAdayi> optik, IEnumerable<EslestirmeAdayi> liste)
    {
        var listeNo = liste.GroupBy(l => l.OgrenciNo, StringComparer.Ordinal)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Id, StringComparer.Ordinal);

        return optik.GroupBy(o => o.OgrenciNo, StringComparer.Ordinal)
            .Where(g => g.Count() == 1 && listeNo.ContainsKey(g.Key))
            .Select(g => new EslesmeCifti(g.Single().Id, listeNo[g.Key]))
            .ToList();
    }

    /// <summary>
    /// Benzer numara önerileri (onay ister). Bir kaydın birden fazla adayı varsa yalnızca baştaki hanesi farklı olan aday
    /// tercih edilir; yine de tek aday kalmıyorsa öneri yapılmaz. Öneri iki yönde de tek ve aynı olmalıdır.
    /// </summary>
    public static IReadOnlyList<EslesmeCifti> Oneriler(IReadOnlyList<EslestirmeAdayi> optik, IReadOnlyList<EslestirmeAdayi> liste)
    {
        var ciftler = (from o in optik
                       from l in liste
                       let hane = BenzerNumaraKurali.FarkliHane(o.OgrenciNo, l.OgrenciNo)
                       where hane is not null
                       select (Optik: o.Id, Liste: l.Id, Bastaki: hane == 0)).ToList();

        var optiginEnIyisi = EnIyiler(ciftler.Select(c => (c.Optik, c.Liste, c.Bastaki)));
        var listeninEnIyisi = EnIyiler(ciftler.Select(c => (c.Liste, c.Optik, c.Bastaki)));

        return optik
            .Where(o => optiginEnIyisi.TryGetValue(o.Id, out var l) && listeninEnIyisi.GetValueOrDefault(l) == o.Id)
            .Select(o => new EslesmeCifti(o.Id, optiginEnIyisi[o.Id]))
            .ToList();
    }

    private static Dictionary<Guid, Guid> EnIyiler(IEnumerable<(Guid Kaynak, Guid Aday, bool Bastaki)> ciftler)
    {
        var sonuc = new Dictionary<Guid, Guid>();
        foreach (var grup in ciftler.GroupBy(c => c.Kaynak))
        {
            var adaylar = grup.ToList();
            if (adaylar.Count > 1)
            {
                adaylar = adaylar.Where(a => a.Bastaki).ToList();
            }

            if (adaylar.Count == 1)
            {
                sonuc[grup.Key] = adaylar[0].Aday;
            }
        }

        return sonuc;
    }
}
