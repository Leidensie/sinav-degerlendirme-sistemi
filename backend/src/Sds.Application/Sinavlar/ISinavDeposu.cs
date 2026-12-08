using Sds.Application.Ortak;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

public interface ISinavDeposu
{
    /// <summary>Sınavı sihirbazın tüm taslak verisiyle (dosyalar, optik kayıtları, liste, anahtar, öğrenciler) getirir; ham dosya içerikleri hariç.</summary>
    Task<Sinav?> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default);

    /// <summary>Dersin tüm sınavları (taslaklar dahil) tam verisiyle; dönem değerlendirmesi için.</summary>
    Task<IReadOnlyList<Sinav>> DersinSinavlariAsync(Guid dersId, CancellationToken ct = default);

    Task<bool> VarMiAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default);

    void Ekle(Sinav sinav);

    void Sil(Sinav sinav);

    void IcerikEkle(SinavDosyaIcerigi icerik);
}

public static class SinavDeposuUzantilari
{
    public static async Task<Sinav> GetirVeyaHataAsync(this ISinavDeposu depo, Guid dersId, SinavTuru tur, CancellationToken ct) =>
        await depo.GetirAsync(dersId, tur, ct)
        ?? throw new BulunamadiHatasi($"Bu derste {DersSilmeKurali.SinavTuruAdi(tur)} sınavı bulunamadı.");
}
