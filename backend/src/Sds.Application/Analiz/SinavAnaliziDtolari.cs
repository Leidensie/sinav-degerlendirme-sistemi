using Sds.Application.Sinavlar;
using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Analiz;

public record GenelBilgiDto(
    string DersKodu,
    string DersAdi,
    string AkademikYil,
    Donem Donem,
    SinavTuru SinavTuru,
    SinavFormati Format,
    int SoruSayisi,
    decimal MaksPuan,
    int KitapcikSayisi,
    DateTimeOffset? TamamlanmaTarihi);

/// <param name="Sayilar">"A".."E" ve "-" (boş) → öğrenci sayısı.</param>
public record SikDagilimiDto(string Kitapcik, int KitapcikSoruNo, string DogruSiklar, int OgrenciSayisi, IReadOnlyDictionary<string, int> Sayilar);

/// <param name="SoruNo">A kitapçığına göre.</param>
/// <param name="Ciktilar">Sorunun bağlı olduğu çıktıların kodları (ÖÇ1, ...).</param>
public record SoruAnaliziDto(
    int SoruNo, decimal Puan, int OgrenciSayisi, int DogruSayisi, decimal? DogruOrani, IReadOnlyList<string> Ciktilar, IReadOnlyList<SikDagilimiDto> Siklar);

/// <param name="Ortalama">Çıktı başarı oranı (%); hesaplanamıyorsa (soru bağlı değil) boş.</param>
/// <param name="UlasanOrani">Eşiğe ulaşan öğrenci yüzdesi.</param>
public record CiktiAnaliziDto(
    Guid Id,
    Guid OgrenmeCiktisiId,
    string Kod,
    string Aciklama,
    IReadOnlyList<int> Sorular,
    decimal ToplamPuan,
    decimal? Ortalama,
    decimal? UlasanOrani,
    int OgrenciSayisi,
    int UlasanSayisi);

/// <param name="SoruNo">A kitapçığına göre.</param>
/// <param name="KitapcikSoruNo">Öğrencinin kendi kitapçığındaki numara.</param>
public record CevapDto(int SoruNo, int KitapcikSoruNo, string Verilen, string DogruSiklar, bool Dogru, decimal Puan, decimal Alinan);

/// <param name="Cevaplar">Optik cevabı olmayan (elle puan girilen) öğrencide boş.</param>
/// <param name="CiktiBasarilari">Sınav çıktısı kimliği → öğrenci çıktı başarısı (%).</param>
public record OgrenciAnaliziDto(
    string OgrenciNo,
    string AdSoyad,
    string? Kitapcik,
    bool ElleGirdi,
    decimal HamPuan,
    decimal DuzeltilmisPuan,
    IReadOnlyList<CevapDto>? Cevaplar,
    IReadOnlyDictionary<Guid, decimal?> CiktiBasarilari);

/// <param name="Kurallar">Sınav tamamlanırken kopyalanan eşikler.</param>
/// <param name="PuanDagilimi">0–10, ..., 90–100 aralıklarındaki öğrenci sayıları.</param>
/// <param name="SoruAnaliziOgrenciSayisi">Soru, şık ve çıktı analizine katılan (optik cevabı olan) öğrenci sayısı.</param>
/// <param name="OptiksizGirenSayisi">Elle puan girildiği için soru analizine katılmayan öğrenci sayısı.</param>
public record SinavAnaliziDto(
    SinavDto Sinav,
    GenelBilgiDto Genel,
    AnalizKurallari Kurallar,
    OzetIstatistik Ozet,
    decimal? BasariOrani,
    int BasariliSayisi,
    IReadOnlyList<int> PuanDagilimi,
    int SoruAnaliziOgrenciSayisi,
    int OptiksizGirenSayisi,
    IReadOnlyList<SoruAnaliziDto> Sorular,
    IReadOnlyList<CiktiAnaliziDto> Ciktilar,
    IReadOnlyList<OgrenciAnaliziDto> Ogrenciler);

public record SinavAnalizRaporVerisi(SinavAnaliziDto Analiz);
