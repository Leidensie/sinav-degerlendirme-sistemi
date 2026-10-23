using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

/// <summary>
/// Sınav kaydı (taslak) açma, getirme ve silme. Her ders + sınav türü için tek kayıt olur (GEREKSINIMLER §6).
/// Derse erişim yetkisi API'deki <c>DersErisimHandler</c>'da denetlenir.
/// </summary>
public class SinavServisi(ISinavDeposu sinavlar, IBirimIs birimIs, TimeProvider saat)
{
    public async Task<SinavDto> OlusturAsync(Guid dersId, Guid kullaniciId, SinavOlusturIstegi istek, CancellationToken ct = default)
    {
        var sinav = new Sinav(dersId, istek.Tur, istek.Format, kullaniciId, saat.GetUtcNow());
        if (sinav.Format == SinavFormati.AcikUclu)
        {
            throw new IsKuraliHatasi("Açık uçlu sınav girişi henüz hazır değil.");
        }

        if (await sinavlar.VarMiAsync(dersId, istek.Tur, ct))
        {
            throw new IsKuraliHatasi(
                $"Bu derste {DersSilmeKurali.SinavTuruAdi(istek.Tur)} sınavı zaten var. Kaldığınız yerden devam edin ya da önce sınavı silin.");
        }

        sinavlar.Ekle(sinav);
        await birimIs.KaydetAsync(ct);
        return SinavEslemesi.Dto(sinav);
    }

    public async Task<SinavDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        SinavEslemesi.Dto(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct));

    /// <summary>Sınav, taslak verisi ve yüklenen dosyalarla birlikte silinir.</summary>
    public async Task SilAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        sinavlar.Sil(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct));
        await birimIs.KaydetAsync(ct);
    }
}
