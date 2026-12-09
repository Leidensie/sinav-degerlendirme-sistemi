using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

public record SinavOlusturIstegi(SinavTuru Tur, SinavFormati Format);

/// <param name="SinavTarihi"><c>null</c> tarihi temizler.</param>
public record SinavTarihiIstegi(DateOnly? SinavTarihi);

/// <param name="TamamlananAdim">0–4; sihirbaz bir sonraki adımda açılır.</param>
public record SinavDto(
    Guid Id,
    SinavTuru Tur,
    SinavFormati Format,
    SinavDurumu Durum,
    int TamamlananAdim,
    DateTimeOffset OlusturmaTarihi,
    DateTimeOffset GuncellemeTarihi,
    DateOnly? SinavTarihi);

// ---- Adım 1 ----

public record OptikDosyaDto(
    string DosyaAdi,
    long Boyut,
    DateTimeOffset YuklemeTarihi,
    string? Kodlama,
    int KayitSayisi,
    int SoruSayisi,
    int BosNumaraSayisi,
    int AnahtarSatiriSayisi,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar);

public record SinifListesiDosyaDto(
    int Sira,
    string DosyaAdi,
    long Boyut,
    DateTimeOffset YuklemeTarihi,
    int OgrenciSayisi,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar);

/// <param name="GuncelOptikFormat">Yeni yüklemede kullanılacak yönetici ayarı.</param>
/// <param name="BirlesimHatalari">İki sınıf listesi arasındaki tekrar eden numaralar.</param>
/// <param name="OgrenciSayisi">Birleştirilmiş listedeki öğrenci sayısı.</param>
public record DosyalarDto(
    SinavDto Sinav,
    OptikDosyaDto? Optik,
    IReadOnlyList<SinifListesiDosyaDto> SinifListeleri,
    int SinifListesiEnFazla,
    IReadOnlyList<DosyaMesaji> BirlesimHatalari,
    IReadOnlyList<DosyaMesaji> BirlesimUyarilari,
    int OgrenciSayisi,
    bool Tamam,
    OptikFormatAyari GuncelOptikFormat);

// ---- Adım 2 ----

/// <param name="Cevaplar">Soru başına doğru şıklar ("A", "CD"); girilmemişse boş.</param>
public record KitapcikAnahtariDto(string Kitapcik, int? KaynakSatirNo, IReadOnlyList<string> Cevaplar, IReadOnlyList<decimal> Puanlar);

public record CevapAnahtariIstegi(
    decimal MaksPuan,
    int SoruSayisi,
    int KitapcikSayisi,
    bool DinamikPuan,
    bool CokluDogru,
    IReadOnlyList<KitapcikAnahtariDto>? Kitapciklar);

/// <param name="Kaydedildi">Anahtar hiç kaydedilmediyse <c>false</c>; değerler önerilen başlangıç değerleridir.</param>
/// <param name="TamamlanmaHatalari">"İleri"yi engelleyen eksikler.</param>
public record CevapAnahtariDto(
    SinavDto Sinav,
    decimal MaksPuan,
    int SoruSayisi,
    int KitapcikSayisi,
    bool DinamikPuan,
    bool CokluDogru,
    IReadOnlyList<KitapcikAnahtariDto> Kitapciklar,
    bool Kaydedildi,
    bool Tamamlandi,
    int? OnerilenSoruSayisi,
    int OnerilenKitapcikSayisi,
    IReadOnlyList<string> Uyarilar,
    IReadOnlyList<string> TamamlanmaHatalari);

/// <summary>"Optikten seç" listesindeki satır.</summary>
/// <param name="AnahtarSatiri">Numarası <c>000000000</c>: cevap anahtarı satırı (öğrenci sayılmaz).</param>
public record OptikSatiriDto(int SatirNo, string OgrenciNo, string AdSoyad, string? Kitapcik, string Cevaplar, bool AnahtarSatiri);

public static class SinavEslemesi
{
    public static SinavDto Dto(Sinav s) =>
        new(s.Id, s.Tur, s.Format, s.Durum, s.TamamlananAdim, s.OlusturmaTarihi, s.GuncellemeTarihi, s.SinavTarihi);
}
