using Sds.Domain.Dersler;

namespace Sds.Domain.Optik;

/// <summary>
/// Optik satırındaki sınav türü alanının değerleri. <c>[AÇIK]</c> Gerçek optik formdaki kodlar netleşmedi;
/// varsayılan 1 = Vize, 2 = Final, 3 = Bütünleme (yönetici ayarı, <c>SistemAyari</c>).
/// </summary>
public record SinavTuruKodlari(IReadOnlyDictionary<string, SinavTuru> Kodlar)
{
    public static readonly SinavTuruKodlari Varsayilan = new(new Dictionary<string, SinavTuru>
    {
        ["1"] = SinavTuru.Vize,
        ["2"] = SinavTuru.Final,
        ["3"] = SinavTuru.Butunleme,
    });

    /// <summary>Kodlar boş olamaz, tekrar edemez ve (alan tanımlıysa) alan uzunluğunu aşamaz.</summary>
    public IReadOnlyList<string> Dogrula(AlanAraligi? alan)
    {
        var hatalar = new List<string>();
        foreach (var tur in Enum.GetValues<SinavTuru>().Where(t => !Kodlar.Values.Contains(t)))
        {
            hatalar.Add($"{TurAdi(tur)} için kod girilmedi.");
        }

        foreach (var kod in Kodlar.Keys)
        {
            if (string.IsNullOrWhiteSpace(kod) || kod != kod.Trim())
            {
                hatalar.Add("Sınav türü kodu boş olamaz ve boşluk içeremez.");
            }
            else if (alan is not null && kod.Length > alan.Uzunluk)
            {
                hatalar.Add($"'{kod}' kodu sınav türü alanından ({alan.Uzunluk} karakter) uzun.");
            }
        }

        return hatalar;
    }

    /// <summary>Tür → kod girdisinden (yönetim paneli) kodları oluşturur; geçersizse <paramref name="kodlar"/> boş döner.</summary>
    public static IReadOnlyList<string> Olustur(IReadOnlyDictionary<SinavTuru, string> turKodlari, AlanAraligi? alan, out SinavTuruKodlari? kodlar)
    {
        kodlar = null;
        var temiz = turKodlari.ToDictionary(x => x.Key, x => x.Value?.Trim() ?? string.Empty);
        var hatalar = temiz.GroupBy(x => x.Value).Where(g => g.Key.Length > 0 && g.Count() > 1)
            .Select(g => $"'{g.Key}' kodu birden fazla sınav türüne verilmiş.")
            .ToList();
        if (hatalar.Count > 0)
        {
            return hatalar;
        }

        var aday = new SinavTuruKodlari(temiz.ToDictionary(x => x.Value, x => x.Key));
        hatalar.AddRange(aday.Dogrula(alan).Distinct());
        if (temiz.Values.Any(v => v.Length == 0) && !hatalar.Any(h => h.StartsWith("Sınav türü kodu boş")))
        {
            hatalar.Add("Sınav türü kodu boş olamaz ve boşluk içeremez.");
        }

        if (hatalar.Count == 0)
        {
            kodlar = aday;
        }

        return hatalar;
    }

    /// <summary>
    /// Kayıtların sınav türü alanı girilen sınavla uyuşmuyorsa uyarılar (karar verildi: uyarı verilir, engellenmez).
    /// Alanı boş kayıtlar dikkate alınmaz.
    /// </summary>
    public IReadOnlyList<string> UyusmazlikUyarilari(IEnumerable<string?> kayitKodlari, SinavTuru sinav)
    {
        var uyarilar = new List<string>();
        foreach (var grup in kayitKodlari.Where(k => !string.IsNullOrWhiteSpace(k)).GroupBy(k => k!.Trim()).OrderBy(g => g.Key))
        {
            if (!Kodlar.TryGetValue(grup.Key, out var tur))
            {
                uyarilar.Add($"{grup.Count()} kayıtta sınav türü alanı tanımsız bir değer içeriyor ('{grup.Key}').");
            }
            else if (tur != sinav)
            {
                uyarilar.Add(
                    $"{grup.Count()} kayıtta sınav türü '{TurAdi(tur)}' ({grup.Key}) işaretli, ancak bu sınav '{TurAdi(sinav)}'. " +
                    "Doğru dosyayı yüklediğinizden emin olun.");
            }
        }

        return uyarilar;
    }

    private static string TurAdi(SinavTuru tur) => DersSilmeKurali.SinavTuruAdi(tur);
}
