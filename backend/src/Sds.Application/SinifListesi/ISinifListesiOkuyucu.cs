using Sds.Application.Ortak;

namespace Sds.Application.SinifListesi;

/// <summary>OBİS sınıf listesi (.xlsx) okuyucusu (GEREKSINIMLER §7.1).</summary>
public interface ISinifListesiOkuyucu
{
    Task<SinifListesiOkumaSonucu> OkuAsync(Stream dosya, CancellationToken ct = default);
}

/// <param name="SatirNo">Excel'deki 1 tabanlı satır numarası.</param>
public record SinifListesiOgrencisi(int SatirNo, string OgrenciNo, string AdSoyad);

/// <param name="SayfaAdi">Başlığın bulunduğu çalışma sayfası; bulunamadıysa boş.</param>
public record SinifListesiOkumaSonucu(
    string? SayfaAdi,
    int? BaslikSatiri,
    IReadOnlyList<SinifListesiOgrencisi> Ogrenciler,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar);
