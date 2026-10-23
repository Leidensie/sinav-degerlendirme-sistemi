using Sds.Application.SinifListesi;

namespace Sds.Application.PuanListesi;

/// <param name="DegerBasliklari">Değer sütununun normalleştirilmiş adları (tam eşleşme, öncelik sırasıyla).</param>
/// <param name="DegerBasligiIcerir">Tam eşleşme yoksa başlığında bunlardan biri geçen tek sütun alınır (GEREKSINIMLER §8).</param>
/// <param name="SoruSutunlariniOku">S1..Sn (veya 1..n, "Soru 1"...) sütunlarını soru puanı olarak oku.</param>
/// <param name="EnFazla">Boşsa üst sınır denetlenmez (sınavın maks puanını çağıran bilir).</param>
/// <param name="DegerSutunu">Kullanıcının seçtiği sütun (1 tabanlı); verilirse başlık aranmaz.</param>
public record PuanListesiSecenekleri(
    IReadOnlyList<string> DegerBasliklari,
    IReadOnlyList<string> DegerBasligiIcerir,
    bool SoruSutunlariniOku,
    decimal EnAz,
    decimal? EnFazla,
    int? DegerSutunu = null)
{
    public BaslikEslemeAyari Basliklar { get; init; } = BaslikEslemeAyari.Varsayilan;

    /// <summary>Açık uçlu sınav puan listesi: PUAN / NOT / SINAVNOTU (+ soru bazlı sütunlar ve TOPLAM).</summary>
    public static readonly PuanListesiSecenekleri SinavPuani = new(
        DegerBasliklari: ["SINAVNOTU", "PUAN", "NOT", "NOTU", "TOPLAM", "TOPLAMPUAN", "SINAVPUANI"],
        DegerBasligiIcerir: ["PUAN", "NOT"],
        SoruSutunlariniOku: true,
        EnAz: 0,
        EnFazla: null);

    /// <summary>Ek not kalemi yükleme şablonu: OGRENCINO, ADSOYAD, SINAVNOTU (GEREKSINIMLER §7.4).</summary>
    public static readonly PuanListesiSecenekleri EkNot = new(
        DegerBasliklari: ["SINAVNOTU", "NOT", "NOTU", "PUAN"],
        DegerBasligiIcerir: ["NOT", "PUAN"],
        SoruSutunlariniOku: false,
        EnAz: 0,
        EnFazla: null);

    /// <summary>GANO listesi: OGRENCINO, GANO; değer 0–4 (GEREKSINIMLER §10).</summary>
    public static readonly PuanListesiSecenekleri Gano = new(
        DegerBasliklari: ["GANO", "AGNO", "GNO", "GENELNOTORTALAMASI"],
        DegerBasligiIcerir: ["GANO", "AGNO"],
        SoruSutunlariniOku: false,
        EnAz: 0,
        EnFazla: 4);
}
