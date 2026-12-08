using Sds.Domain.Ogrenciler;

namespace Sds.Domain.Eslestirme;

/// <summary>Eşleştirmeye giren kayıt: optik kaydı ya da sınıf listesi öğrencisi.</summary>
public record EslestirmeAdayi(Guid Id, string OgrenciNo, string AdSoyad = "");

public record EslesmeCifti(Guid OptikId, Guid ListeId);

public enum OneriTuru
{
    /// <summary>Aynı uzunlukta, tek hanesi farklı numara.</summary>
    BenzerNumara = 1,

    /// <summary>Numarası boş ya da tutmayan kayıtta ad soyad benzerliği.</summary>
    BenzerAd = 2,

    /// <summary>Optik numarasında okunamayan hane var; o hane joker sayılınca listedeki tek numarayla tutuyor.</summary>
    OkunamayanHane = 3,
}

/// <summary>Onay bekleyen eşleştirme önerisi.</summary>
public record EslesmeOnerisi(Guid OptikId, Guid ListeId, OneriTuru Tur);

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

    /// <summary>
    /// Okunamayan haneli optik numaraları için öneriler (onay ister): okunamayan haneler joker sayılınca listede tek numarayla tutuyorsa
    /// (<see cref="BenzerNumaraKurali.JokerHane"/>). Öneri iki yönde de tek ve aynı olmalıdır.
    /// </summary>
    public static IReadOnlyList<EslesmeCifti> OkunamayanHaneOnerileri(IReadOnlyList<EslestirmeAdayi> optik, IReadOnlyList<EslestirmeAdayi> liste)
    {
        var ciftler = (from o in optik
                       from l in liste
                       where BenzerNumaraKurali.JokerHane(o.OgrenciNo, l.OgrenciNo) is not null
                       select (Optik: o.Id, Liste: l.Id)).ToList();
        return TekVeKarsilikli(optik, ciftler);
    }

    /// <summary>
    /// Ad soyad önerileri (onay ister): numarası boş (<c>BOS-01</c>) ya da hiçbir numarayla tutmayan kayıtlar için
    /// <see cref="AdSoyadKurali.GucluBenzerMi"/>. Yalnızca tek güçlü aday varsa önerilir; öneri iki yönde de tek ve aynı olmalıdır
    /// (listede aynı adlı iki öğrenci ya da aynı öğrenciye benzeyen iki optik kaydı varsa öneri yapılmaz).
    /// </summary>
    public static IReadOnlyList<EslesmeCifti> AdOnerileri(IReadOnlyList<EslestirmeAdayi> optik, IReadOnlyList<EslestirmeAdayi> liste)
    {
        var ciftler = (from o in optik
                       from l in liste
                       where AdSoyadKurali.GucluBenzerMi(o.AdSoyad, l.AdSoyad)
                       select (Optik: o.Id, Liste: l.Id)).ToList();
        return TekVeKarsilikli(optik, ciftler);
    }

    /// <summary>Yalnızca tek adayı olan ve adayının da tek adayı kendisi olan optik kayıtlarının çiftleri.</summary>
    private static List<EslesmeCifti> TekVeKarsilikli(IReadOnlyList<EslestirmeAdayi> optik, List<(Guid Optik, Guid Liste)> ciftler)
    {
        var optikAdaylari = ciftler.GroupBy(c => c.Optik).ToDictionary(g => g.Key, g => g.Select(c => c.Liste).ToList());
        var listeAdaylari = ciftler.GroupBy(c => c.Liste).ToDictionary(g => g.Key, g => g.Count());

        return optik
            .Where(o => optikAdaylari.TryGetValue(o.Id, out var adaylar) && adaylar.Count == 1 && listeAdaylari[adaylar[0]] == 1)
            .Select(o => new EslesmeCifti(o.Id, optikAdaylari[o.Id][0]))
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
