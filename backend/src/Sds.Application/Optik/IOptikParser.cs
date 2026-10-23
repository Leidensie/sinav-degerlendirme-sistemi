using Sds.Domain.Optik;

namespace Sds.Application.Optik;

/// <summary>
/// Optik okuyucu .txt dosyasını ayrıştırır. Alan konumları her zaman dışarıdan verilen ayardan okunur;
/// format değişirse yalnızca ayar (veya bu arayüzün uygulaması) değişir.
/// </summary>
public interface IOptikParser
{
    /// <exception cref="Sds.Domain.IsKuraliHatasi">Ayar geçersizse.</exception>
    Task<OptikOkumaSonucu> AyristirAsync(Stream dosya, OptikFormatAyari ayar, CancellationToken ct = default);
}
