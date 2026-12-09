using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Ayarlar;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Optik;

namespace Sds.Application.Ayarlar;

/// <param name="Semalar">Tanımlı harf notu şemaları; etkin olan <c>Yonetmelik.HarfSemasi</c>.</param>
/// <param name="CiktiEsigi">Çıktıya ulaşma eşiği, % (analiz kuralları).</param>
public record NotlandirmaAyarlariDto(
    NotlandirmaYonetmeligi Yonetmelik,
    IReadOnlyList<HarfNotuSemasi> Semalar,
    decimal CiktiEsigi,
    DateTimeOffset? GuncellemeTarihi);

/// <param name="SemaAdi">Seçilen ya da yeni şemanın adı; alt sınırları değişen şema yeni sürüm alır.</param>
public record NotlandirmaIstegi(
    string SemaAdi,
    IReadOnlyList<HarfAraligi> Araliklar,
    decimal VizeAgirligi,
    decimal FinalAgirligi,
    decimal GecmeEsigi,
    IReadOnlyList<string> SartliHarfler,
    decimal GanoEsigi,
    decimal CiktiEsigi);

/// <param name="SinavTuruKodlari">Sınav türü → optikteki kodu.</param>
/// <param name="OrnekSatirlar">Canlı önizleme için gerçek düzende sahte satırlar.</param>
public record OptikFormAyarlariDto(
    OptikFormatAyari Format,
    IReadOnlyDictionary<SinavTuru, string> SinavTuruKodlari,
    IReadOnlyList<string> OrnekSatirlar,
    DateTimeOffset? GuncellemeTarihi);

public record OptikFormIstegi(OptikFormatAyari Format, IReadOnlyDictionary<SinavTuru, string> SinavTuruKodlari);

/// <summary>
/// Yönetim paneli › Notlandırma Yönetmeliği ve Optik Form Ayarları (GEREKSINIMLER §11). Değişiklikler yalnız bundan sonraki
/// hesaplamalara uygulanır: tamamlanmış sınavlar ve açılmış dönem değerlendirmeleri kendi snapshot'larını kullanır (§5).
/// Geçme eşiği tek yerde, yönetmelikte tutulur; analiz kurallarının geçme eşiği ondan okunur.
/// </summary>
public class AyarYonetimServisi(SistemAyarlari ayarlar, IBirimIs birimIs)
{
    public async Task<NotlandirmaAyarlariDto> NotlandirmaAsync(CancellationToken ct = default) => new(
        await ayarlar.NotlandirmaYonetmeligiAsync(ct),
        await ayarlar.HarfNotuSemalariAsync(ct),
        (await ayarlar.AnalizKurallariAsync(ct)).CiktiEsigi,
        await ayarlar.GuncellemeTarihiAsync(SistemAyari.NotlandirmaYonetmeligi, ct));

    public async Task<NotlandirmaAyarlariDto> NotlandirmaKaydetAsync(NotlandirmaIstegi istek, CancellationToken ct = default)
    {
        var (semalar, sema) = HarfSemasiKatalogu.Kaydet(await ayarlar.HarfNotuSemalariAsync(ct), istek.SemaAdi, istek.Araliklar ?? []);
        var yonetmelik = new NotlandirmaYonetmeligi(
            sema,
            istek.VizeAgirligi,
            istek.FinalAgirligi,
            istek.GecmeEsigi,
            (istek.SartliHarfler ?? []).Select(h => TurkceMetin.BuyukHarf(h.Trim())).Distinct().ToList(),
            istek.GanoEsigi);
        var analiz = new AnalizKurallari(istek.GecmeEsigi, istek.CiktiEsigi);
        var hatalar = yonetmelik.Dogrula().Concat(analiz.Dogrula()).Distinct().ToList();
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar));
        }

        await ayarlar.YazAsync(SistemAyari.HarfNotuSemalari, semalar, ct);
        await ayarlar.YazAsync(SistemAyari.NotlandirmaYonetmeligi, yonetmelik, ct);
        await ayarlar.YazAsync(SistemAyari.AnalizKurallari, analiz, ct);
        await birimIs.KaydetAsync(ct);
        return await NotlandirmaAsync(ct);
    }

    public async Task<NotlandirmaAyarlariDto> SemaSilAsync(string ad, CancellationToken ct = default)
    {
        var etkin = (await ayarlar.NotlandirmaYonetmeligiAsync(ct)).HarfSemasi.Ad;
        await ayarlar.YazAsync(SistemAyari.HarfNotuSemalari, HarfSemasiKatalogu.Sil(await ayarlar.HarfNotuSemalariAsync(ct), ad, etkin), ct);
        await birimIs.KaydetAsync(ct);
        return await NotlandirmaAsync(ct);
    }

    public async Task<OptikFormAyarlariDto> OptikFormAsync(CancellationToken ct = default) => new(
        await ayarlar.OptikFormatAsync(ct),
        (await ayarlar.SinavTuruKodlariAsync(ct)).Kodlar.ToDictionary(x => x.Value, x => x.Key),
        OptikOrnekSatirlari.Satirlar,
        await ayarlar.GuncellemeTarihiAsync(SistemAyari.OptikFormat, ct));

    public async Task<OptikFormAyarlariDto> OptikFormKaydetAsync(OptikFormIstegi istek, CancellationToken ct = default)
    {
        if (istek.Format is null)
        {
            throw new IsKuraliHatasi("Optik form ayarı eksik.");
        }

        var hatalar = istek.Format.Dogrula().ToList();
        hatalar.AddRange(SinavTuruKodlari.Olustur(istek.SinavTuruKodlari ?? new Dictionary<SinavTuru, string>(), istek.Format.SinavTuru, out var kodlar));
        if (hatalar.Count > 0)
        {
            throw new IsKuraliHatasi(string.Join(" ", hatalar.Distinct()));
        }

        await ayarlar.YazAsync(SistemAyari.OptikFormat, istek.Format, ct);
        await ayarlar.YazAsync(SistemAyari.OptikSinavTuruKodlari, kodlar!, ct);
        await birimIs.KaydetAsync(ct);
        return await OptikFormAsync(ct);
    }
}
