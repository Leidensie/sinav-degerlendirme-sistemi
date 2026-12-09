using Sds.Application.Puanlama;
using Sds.Application.PuanListesi;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Application.DonemDegerlendirme;

public record DonemDersBilgisiDto(Guid Id, string Kod, string Ad, string AkademikYil, Donem Donem);

/// <param name="BasariOrani">Sınavın kendi geçme eşiğine göre.</param>
/// <param name="SinavTarihi">Sınava girilmişse sınav tarihi (raporda gösterilir).</param>
public record DonemSinavOzetiDto(SinavTuru Tur, SinavFormati Format, decimal MaksPuan, OzetIstatistik Ozet, decimal? BasariOrani, DateOnly? SinavTarihi);

/// <param name="Vize">100 üzerinden puan; girmediyse ya da listede yoksa boş ("-").</param>
/// <param name="Etkin">Etkin sınav puanı (final ya da bütünleme, hangisi lehine ise).</param>
/// <param name="SinavlaraGirmedi">Hiçbir sınava girmedi (düşük notla kalandan ayrı).</param>
/// <param name="GanoIleKarar">Şartlı harf aldı, durumu girilen GANO'ya göre belirlendi.</param>
/// <param name="EksikListeler">Bulunmadığı ana sınav listeleri (uyarı).</param>
public record DonemOgrencisiDto(
    string OgrenciNo,
    string AdSoyad,
    decimal? Vize,
    decimal? Final,
    decimal? Butunleme,
    decimal? Etkin,
    EtkinSinav EtkinSinav,
    decimal Agirlikli,
    string Harf,
    DonemDurumu Durum,
    bool SinavlaraGirmedi,
    bool GanoIleKarar,
    decimal? Gano,
    IReadOnlyList<SinavTuru> EksikListeler);

public record DonemCiktiSinavDto(SinavTuru Tur, decimal? Ortalama, decimal? UlasanOrani, int OgrenciSayisi);

/// <param name="Ortalama">Dönem çıktı başarısı (öğrenci bazında vize + etkin sınav, sınav ağırlıklarıyla); hesaplanamıyorsa boş.</param>
public record DonemCiktisiDto(
    Guid OgrenmeCiktisiId,
    string Kod,
    string Aciklama,
    IReadOnlyList<DonemCiktiSinavDto> Sinavlar,
    decimal? Ortalama,
    decimal? UlasanOrani,
    int OgrenciSayisi,
    int UlasanSayisi);

/// <summary>Dönem Analiz Raporu (GEREKSINIMLER §9.4).</summary>
/// <param name="Kurallar">Dönem kaydına kopyalanmış kurallar (snapshot).</param>
/// <param name="KuralTarihi">Kuralların kopyalandığı an.</param>
/// <param name="GuncelKurallarFarkli">Yönetici kuralları değiştirmiş; "Güncel kurallarla yeniden hesapla" önerilir.</param>
/// <param name="HarfDagilimi">Sınavlara girenlerin harf dağılımı (şema sırasıyla).</param>
/// <param name="AgirlikliDagilim">Girenlerin ağırlıklı ortalaması için 0–10 ... 90–100 aralıkları.</param>
/// <param name="Uyarilar">Hesaba katılmayan (taslak) sınavlar vb.</param>
public record DonemDegerlendirmeDto(
    DonemDersBilgisiDto Ders,
    DonemKurallari Kurallar,
    DateTimeOffset KuralTarihi,
    bool GuncelKurallarFarkli,
    DonemOzeti Ozet,
    IReadOnlyList<HarfSayisi> HarfDagilimi,
    IReadOnlyList<int> AgirlikliDagilim,
    IReadOnlyList<DonemSinavOzetiDto> Sinavlar,
    IReadOnlyList<DonemOgrencisiDto> Ogrenciler,
    IReadOnlyList<DonemCiktisiDto> Ciktilar,
    IReadOnlyList<string> Uyarilar);

/// <summary>Dönem Excel'i (4 sayfa) için veri; sınav harfleri dönem kaydındaki şemayla, 100 üzerinden puana göre.</summary>
/// <param name="SinavHarfleri">Öğrenci no → sınav türü → harf (yalnız girdiği sınavlar).</param>
public record DonemExcelVerisi(DonemDegerlendirmeDto Rapor, IReadOnlyDictionary<string, IReadOnlyDictionary<SinavTuru, string>> SinavHarfleri);

public record GanoGirdisi(string OgrenciNo, decimal? Gano);

/// <summary>Tablodan tek tek GANO; boş değer siler.</summary>
public record GanoIstegi(IReadOnlyList<GanoGirdisi>? Degerler);

/// <param name="SutunSecimiGerekli">GANO sütunu bulunamadı; <see cref="Sutunlar"/>'dan seçilip yeniden gönderilmeli. Hiçbir şey yazılmadı.</param>
/// <param name="Yazilan">GANO'su yazılan öğrenci sayısı.</param>
/// <param name="ListedeOlmayanlar">Numarası dönem listesinde olmayan satırlar (alınmadı).</param>
/// <param name="BosDeger">GANO'su boş olduğu için atlanan satırlar.</param>
public record GanoYuklemeSonucuDto(
    bool SutunSecimiGerekli,
    IReadOnlyList<SutunBilgisi> Sutunlar,
    int Yazilan,
    IReadOnlyList<YuklenmeyenSatirDto> ListedeOlmayanlar,
    int BosDeger,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar,
    DonemDegerlendirmeDto? Rapor);

public interface IDonemDegerlendirmesiDeposu
{
    /// <summary>Dersin dönem kaydını GANO'larıyla getirir.</summary>
    Task<DonemDegerlendirmesi?> GetirAsync(Guid dersId, CancellationToken ct = default);

    void Ekle(DonemDegerlendirmesi kayit);
}
