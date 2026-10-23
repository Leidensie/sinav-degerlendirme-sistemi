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
