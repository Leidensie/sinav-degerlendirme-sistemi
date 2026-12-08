using Sds.Application.PuanListesi;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Notlandirma;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Puanlama;

/// <param name="DegerEnAz">Kalemde girilebilecek en küçük değer (ek puanda −Maks, ağırlıklıda 0).</param>
public record EkNotKalemiDto(Guid Id, string Ad, EkNotTuru Tur, decimal? Agirlik, int Sira, decimal DegerEnAz, decimal DegerEnFazla, int DegerSayisi);

/// <param name="Durum">Eşleştirmedeki durum; sınava girmiş sayılıp sayılmadığı <see cref="Girdi"/>'dir.</param>
/// <param name="Girdi">Sınava girmiş sayılır (istatistiklere katılır): optik kaydı eşleşti ya da "Girmedi" öğrenciye elle puan girildi.</param>
/// <param name="ElleGirdi">Optik kaydı yok ama elle puan girildi (optik kağıdı okunamadı / kayboldu).</param>
/// <param name="Kalemler">Kalem kimliği → değer (girilmemişse boş).</param>
/// <param name="HamElle">Ham puan elle girildi; <see cref="HesaplananHam"/> optikten hesaplanandır.</param>
/// <param name="HamDegisti">Elle girildikten sonra hesaplanan ham puan değişti.</param>
/// <param name="Harf">Düzeltilmiş puanın harf notu (sınava girmediyse boş).</param>
public record NotSatiriDto(
    Guid Id,
    string OgrenciNo,
    string AdSoyad,
    OgrenciDurumu Durum,
    bool Girdi,
    bool ElleGirdi,
    string? Kitapcik,
    decimal HesaplananHam,
    decimal HamPuan,
    IReadOnlyDictionary<Guid, decimal?> Kalemler,
    decimal HesaplananDuzeltilmis,
    decimal DuzeltilmisPuan,
    bool HamElle,
    bool DuzeltilmisElle,
    bool HamDegisti,
    bool DuzeltilmisDegisti,
    string? Harf);

/// <param name="Hazir">Eşleştirme adımı tamamlandı; tablo ve işlemler açık.</param>
/// <param name="TablodaOlmayanNumaralar">Değeri ya da elle düzeltmesi saklı ama listede olmayan öğrenciler.</param>
/// <param name="GozArdiSayisi">Eşleştirmede göz ardı edilen, tabloda gösterilmeyen kayıtlar.</param>
/// <param name="HarfSemasi">Harf sütununda kullanılan şema: tamamlanmış sınavda snapshot, taslakta güncel şema.</param>
public record NotDuzenlemeDto(
    SinavDto Sinav,
    bool Hazir,
    bool Tamamlandi,
    decimal MaksPuan,
    IReadOnlyList<EkNotKalemiDto> Kalemler,
    decimal AgirlikToplami,
    IReadOnlyList<NotSatiriDto> Ogrenciler,
    OzetIstatistik Ozet,
    IReadOnlyList<string> TablodaOlmayanNumaralar,
    int GozArdiSayisi,
    HarfNotuSemasi HarfSemasi);

public record KalemIstegi(string Ad, EkNotTuru Tur, decimal? Agirlik);

public record DegerGirdisi(string OgrenciNo, decimal? Deger);

/// <summary>Tablodan tek değer ya da seçili öğrencilere "herkese aynı değer".</summary>
public record DegerlerIstegi(IReadOnlyList<DegerGirdisi>? Degerler);

/// <param name="YeniPuan">Boşsa düzeltme kaldırılır.</param>
public record ElleDuzeltIstegi(string OgrenciNo, PuanAlani Alan, decimal? YeniPuan, string? Aciklama);

/// <param name="GirmeyeneGirildi">Puan, öğrenci "Girmedi" görünürken girildi.</param>
public record ElleDuzeltmeDto(
    int Sira,
    PuanAlani Alan,
    decimal? EskiPuan,
    decimal? YeniPuan,
    decimal? HesaplananPuan,
    string? Aciklama,
    bool GirmeyeneGirildi,
    string Kullanici,
    DateTimeOffset Tarih);

/// <summary>Excel'den ek not yükleme: değerler mevcut bir kaleme (<see cref="KalemId"/>) ya da yeni bir kaleme yazılır.</summary>
/// <param name="DegerSutunu">Değer sütunu bulunamadığında kullanıcının seçtiği sütun (1 tabanlı).</param>
public record EkNotYuklemeIstegi(Guid? KalemId, string? YeniKalemAdi, EkNotTuru? YeniKalemTuru, decimal? YeniKalemAgirligi, int? DegerSutunu);

public record YuklenmeyenSatirDto(int SatirNo, string OgrenciNo, string AdSoyad);

/// <param name="SutunSecimiGerekli">Değer sütunu bulunamadı; <see cref="Sutunlar"/>'dan seçilip yeniden gönderilmeli. Hiçbir şey yazılmadı.</param>
/// <param name="Yazilan">Değeri yazılan öğrenci sayısı.</param>
/// <param name="Girmeyen">Yazılanlardan sınava girmemiş olanlar (değer saklanır, uygulanmaz).</param>
/// <param name="ListedeOlmayanlar">Numarası bu sınavın listesinde olmayan satırlar.</param>
/// <param name="BosDeger">Değeri boş olduğu için atlanan satırlar.</param>
/// <param name="Hatalar">Okunamayan satırlar (bu satırlar yazılmadı).</param>
public record EkNotYuklemeSonucuDto(
    bool SutunSecimiGerekli,
    IReadOnlyList<SutunBilgisi> Sutunlar,
    Guid? KalemId,
    string? KalemAdi,
    int Yazilan,
    int Girmeyen,
    IReadOnlyList<YuklenmeyenSatirDto> ListedeOlmayanlar,
    int BosDeger,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar,
    NotDuzenlemeDto? Tablo);

/// <summary>Not tablosu Excel'i için hazır veri.</summary>
public record NotTablosuRaporVerisi(string DersKodu, string DersAdi, string SinavTuru, NotDuzenlemeDto Tablo);

/// <summary>Ek not yükleme şablonu: tablodaki öğrenciler, değer sütunu boş.</summary>
public record EkNotSablonuVerisi(string DersKodu, string SinavTuru, IReadOnlyList<NotSatiriDto> Ogrenciler);
