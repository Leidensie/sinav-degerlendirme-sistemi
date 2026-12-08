using Sds.Domain;

namespace Sds.Application.PuanListesi;

/// <summary>
/// Öğrenci no + sayısal değer içeren Excel listelerini okur: açık uçlu sınav puanları (soru bazlı S1..Sn dahil),
/// ek not kalemi (OGRENCINO, ADSOYAD, SINAVNOTU) ve GANO listeleri. Hangi sütunun okunacağı seçeneklerle belirlenir.
/// </summary>
public interface IPuanListesiOkuyucu
{
    Task<PuanListesiOkumaSonucu> OkuAsync(Stream dosya, PuanListesiSecenekleri secenekler, CancellationToken ct = default);
}

/// <param name="Puan">Okunan değer; soru sütunları varsa soru puanlarının toplamı. Boşsa öğrenci sınava girmemiştir.</param>
/// <param name="SoruPuanlari">Soru sütunu yoksa boş liste; varsa soru sayısı uzunluğunda (boş hücre = <c>null</c>).</param>
/// <param name="DosyaDegeri">Değer sütunundaki (SINAVNOTU) değer; soru sütunları varken de dosyada yazan toplam.</param>
public record PuanSatiri(int SatirNo, string OgrenciNo, string AdSoyad, decimal? Puan, IReadOnlyList<decimal?> SoruPuanlari, decimal? DosyaDegeri = null);

/// <param name="No">1 tabanlı Excel sütun numarası.</param>
public record SutunBilgisi(int No, string Baslik);

/// <param name="Sutunlar">Başlık satırındaki dolu sütunlar; değer sütunu bulunamazsa kullanıcıya seçtirmek için.</param>
/// <param name="DegerSutunu">Okunan değer sütunu; bulunamadıysa boş.</param>
/// <param name="SoruSayisi">Soru bazlı sütun sayısı (yoksa 0).</param>
public record PuanListesiOkumaSonucu(
    string? SayfaAdi,
    int? BaslikSatiri,
    IReadOnlyList<SutunBilgisi> Sutunlar,
    int? DegerSutunu,
    int SoruSayisi,
    IReadOnlyList<PuanSatiri> Satirlar,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar)
{
    /// <summary>Ne değer sütunu ne de soru sütunu bulundu: kullanıcıdan sütun seçmesi istenmeli.</summary>
    public bool SutunSecimiGerekli => DegerSutunu is null && SoruSayisi == 0;
}
