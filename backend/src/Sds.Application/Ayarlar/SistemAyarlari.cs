using System.Text.Json;
using System.Text.Json.Serialization;
using Sds.Application.Ortak;
using Sds.Domain.Ayarlar;
using Sds.Domain.Notlandirma;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;

namespace Sds.Application.Ayarlar;

public interface ISistemAyariDeposu
{
    Task<SistemAyari?> GetirAsync(string anahtar, CancellationToken ct = default);

    void Ekle(SistemAyari ayar);
}

/// <summary>
/// Yönetici ayarlarının okunduğu yer. Kayıt yoksa (ya da bozuksa) varsayılan değer kullanılır; ilk açılışta varsayılanlar
/// veritabanına yazılır (<see cref="VarsayilanlariEkleAsync"/>). Düzenleme sayfası Aşama 10'da.
/// </summary>
public class SistemAyarlari(ISistemAyariDeposu depo, IBirimIs birimIs, TimeProvider saat)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Optik alan konumları; geçersizse varsayılan.</summary>
    public async Task<OptikFormatAyari> OptikFormatAsync(CancellationToken ct = default)
    {
        var ayar = await OkuAsync<OptikFormatAyari>(SistemAyari.OptikFormat, ct);
        return ayar is not null && ayar.Dogrula().Count == 0 ? ayar : OptikFormatAyari.Varsayilan;
    }

    public async Task<SinavTuruKodlari> SinavTuruKodlariAsync(CancellationToken ct = default) =>
        await OkuAsync<SinavTuruKodlari>(SistemAyari.OptikSinavTuruKodlari, ct) ?? SinavTuruKodlari.Varsayilan;

    /// <summary>Başarı oranı ve çıktı eşikleri (sınav tamamlanırken sınava kopyalanır); geçersizse varsayılan.</summary>
    public async Task<AnalizKurallari> AnalizKurallariAsync(CancellationToken ct = default)
    {
        var ayar = await OkuAsync<AnalizKurallari>(SistemAyari.AnalizKurallari, ct);
        return ayar is not null && ayar.Dogrula().Count == 0 ? ayar : AnalizKurallari.Varsayilan;
    }

    /// <summary>
    /// Notlandırma yönetmeliği (harf şeması, ağırlıklar, geçme ve GANO kuralı); geçersizse varsayılan. Sınav tamamlanırken şeması
    /// sınava, dönem değerlendirmesi açılırken tamamı dönem kaydına kopyalanır.
    /// </summary>
    public async Task<NotlandirmaYonetmeligi> NotlandirmaYonetmeligiAsync(CancellationToken ct = default)
    {
        var ayar = await OkuAsync<NotlandirmaYonetmeligi>(SistemAyari.NotlandirmaYonetmeligi, ct);
        return ayar is not null && ayar.Dogrula().Count == 0 ? ayar : NotlandirmaYonetmeligi.Varsayilan;
    }

    /// <summary>
    /// Eksik ayarları varsayılanla ekler. Optik format ayarı hâlâ Aşama 2'nin varsayılanıysa (yönetici değiştirmemiş demektir;
    /// düzenleme sayfası henüz yok) gerçek formata göre güncellenen varsayılanla değiştirilir. Sınavların snapshot'ları etkilenmez.
    /// </summary>
    public async Task VarsayilanlariEkleAsync(CancellationToken ct = default)
    {
        var eklendi = await EskiOptikVarsayilaniniGuncelleAsync(ct);
        eklendi |= await EksikseEkleAsync(SistemAyari.OptikFormat, OptikFormatAyari.Varsayilan, ct);
        eklendi |= await EksikseEkleAsync(SistemAyari.OptikSinavTuruKodlari, SinavTuruKodlari.Varsayilan, ct);
        eklendi |= await EksikseEkleAsync(SistemAyari.AnalizKurallari, AnalizKurallari.Varsayilan, ct);
        eklendi |= await EksikseEkleAsync(SistemAyari.NotlandirmaYonetmeligi, NotlandirmaYonetmeligi.Varsayilan, ct);
        if (eklendi)
        {
            await birimIs.KaydetAsync(ct);
        }
    }

    private async Task<bool> EskiOptikVarsayilaniniGuncelleAsync(CancellationToken ct)
    {
        if (await depo.GetirAsync(SistemAyari.OptikFormat, ct) is not { } kayit
            || await OkuAsync<OptikFormatAyari>(SistemAyari.OptikFormat, ct) != OptikFormatAyari.EskiVarsayilan)
        {
            return false;
        }

        kayit.Guncelle(JsonSerializer.Serialize(OptikFormatAyari.Varsayilan, Json), saat.GetUtcNow());
        return true;
    }

    private async Task<bool> EksikseEkleAsync<T>(string anahtar, T deger, CancellationToken ct)
    {
        if (await depo.GetirAsync(anahtar, ct) is not null)
        {
            return false;
        }

        depo.Ekle(new SistemAyari(anahtar, JsonSerializer.Serialize(deger, Json), saat.GetUtcNow()));
        return true;
    }

    private async Task<T?> OkuAsync<T>(string anahtar, CancellationToken ct)
        where T : class
    {
        var kayit = await depo.GetirAsync(anahtar, ct);
        if (kayit is null)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(kayit.DegerJson, Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
