using Sds.Domain;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

/// <summary>Açık uçlu 2. adım (Soru Sayısı). Hiç kaydedilmediyse soru sayısı listedeki S sütunlarından önerilir.</summary>
/// <param name="SoruPuanlari">Soru tam puanları p(s); dinamikse eşit dağıtılmış.</param>
public record SoruYapisiDto(
    SinavDto Sinav,
    int SoruSayisi,
    decimal MaksPuan,
    bool DinamikPuan,
    IReadOnlyList<decimal> SoruPuanlari,
    bool Kaydedildi,
    bool Tamamlandi,
    int? OnerilenSoruSayisi);

/// <param name="SoruPuanlari">Dinamik puanda boş bırakılır.</param>
public record SoruYapisiIstegi(int SoruSayisi, decimal MaksPuan, bool DinamikPuan, IReadOnlyList<decimal>? SoruPuanlari);

/// <param name="SoruPuanlari">Soru bazlı değilse boş.</param>
/// <param name="SinavNotu">Dosyadaki SINAVNOTU ya da elle girilen toplam.</param>
/// <param name="HamPuan">Tam sayıya yuvarlanmış ham puan; girmediyse boş.</param>
public record NotYuklemeSatiriDto(
    string OgrenciNo,
    string AdSoyad,
    bool Girdi,
    decimal? Toplam,
    decimal? HamPuan,
    decimal? SinavNotu,
    IReadOnlyList<decimal?>? SoruPuanlari,
    PuanKaynagi? Kaynak,
    int? SatirNo,
    IReadOnlyList<string> Hatalar,
    IReadOnlyList<string> Uyarilar);

/// <param name="Hazir">2. adım tamamlandı (soru yapısı belli); değilse tablo gösterilir ama doğrulanmaz.</param>
public record NotYuklemeDto(
    SinavDto Sinav,
    bool Hazir,
    bool Tamamlandi,
    int SoruSayisi,
    decimal MaksPuan,
    IReadOnlyList<decimal> SoruPuanlari,
    IReadOnlyList<NotYuklemeSatiriDto> Ogrenciler,
    int Giren,
    int SoruBazli,
    IReadOnlyList<string> TamamlanmaHatalari);

/// <summary>Tablodan elle: <see cref="SoruPuanlari"/> doluysa soru bazlı, değilse <see cref="SinavNotu"/>; ikisi de boşsa girmedi.</summary>
public record ElleNotIstegi(string OgrenciNo, decimal? SinavNotu, IReadOnlyList<decimal?>? SoruPuanlari);

/// <param name="SutunSecimiGerekli">Puan sütunu bulunamadı; <paramref name="Sutunlar"/>'dan seçilip <c>degerSutunu</c> ile yeniden yüklenmeli.</param>
/// <param name="ListedeOlmayanlar">Puan dosyasında olup sınıf listesinde olmayan numaralar (alınmadı).</param>
public record PuanYuklemeSonucuDto(
    bool SutunSecimiGerekli,
    IReadOnlyList<Sds.Application.PuanListesi.SutunBilgisi> Sutunlar,
    int Yazilan,
    int Girmedi,
    int SoruSayisi,
    IReadOnlyList<Sds.Application.Puanlama.YuklenmeyenSatirDto> ListedeOlmayanlar,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar,
    NotYuklemeDto? Tablo);

/// <summary>Doldurulacak puan şablonu (OGRENCINO, ADSOYAD, S1..Sn, SINAVNOTU).</summary>
public record PuanSablonuVerisi(string DersKodu, string SinavTuru, int SoruSayisi, IReadOnlyList<(string OgrenciNo, string AdSoyad)> Ogrenciler);
