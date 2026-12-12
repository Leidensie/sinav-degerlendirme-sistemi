using Sds.Application.Dersler;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Raporlar;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Raporlar;

public interface IRaporGonderimiDeposu
{
    Task<IReadOnlyList<RaporGonderimi>> DersinRaporlariAsync(Guid dersId, CancellationToken ct = default);

    Task<RaporGonderimi?> IdIleGetirAsync(Guid id, CancellationToken ct = default);

    /// <summary>Durumu Gönderildi olanlar; bölüm verilirse yalnız o bölümünkiler. Yeniden eskiye.</summary>
    Task<IReadOnlyList<RaporGonderimi>> GonderilmislerAsync(Guid? bolumId, CancellationToken ct = default);

    void Ekle(RaporGonderimi rapor);
}

public record RaporGecmisiDto(DateTimeOffset Tarih, string KullaniciAdi, RaporDurumu Durum, string? Aciklama);

/// <param name="Id">Hiç gönderilmemişse boş.</param>
/// <param name="GonderilemezNedeni">Rapor henüz hazır değilse (sınav tamamlanmadı vb.) nedeni; hazırsa boş.</param>
public record RaporDurumuDto(
    Guid? Id,
    RaporTuru Tur,
    SinavTuru? SinavTuru,
    RaporDurumu Durum,
    DateTimeOffset? GonderimTarihi,
    string? RevizyonAciklamasi,
    string? GonderilemezNedeni,
    IReadOnlyList<RaporGecmisiDto> Gecmis);

public record RaporGonderIstegi(RaporTuru Tur, SinavTuru? SinavTuru);

public record RevizyonIstegi(string? Aciklama);

public record GonderilenRaporDto(
    Guid Id,
    Guid DersId,
    string DersKodu,
    string DersAdi,
    string Donem,
    Guid BolumId,
    RaporTuru Tur,
    SinavTuru? SinavTuru,
    SinavFormati? Format,
    DateTimeOffset GonderimTarihi,
    string GonderenAdi);

/// <summary>
/// Raporların bölüm başkanlığına gönderilmesi (GEREKSINIMLER-v2 §4). Gönderen dersin eğitmenidir (yardımcı gönderemez, politika
/// denetler). Bölüm başkanı yalnız kendi bölümünün gönderilmiş raporlarını görür ve revizyon ister; Dekanlık tümünü görür.
/// </summary>
public class RaporGonderimServisi(
    IRaporGonderimiDeposu raporlar,
    IDersDeposu dersler,
    IDersSinavSorgusu sinavlar,
    IKullaniciDeposu kullanicilar,
    IBirimIs birimIs,
    TimeProvider saat)
{
    public const string DegisiklikNedeni = "Sınav verisi değişti, rapor taslağa döndü.";

    private static readonly SinavTuru[] Turler = [SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme];

    /// <summary>Dersin raporları: girilmiş her sınavın analizi ve dönem değerlendirmesi.</summary>
    public async Task<IReadOnlyList<RaporDurumuDto>> DersinRaporlariAsync(Guid dersId, CancellationToken ct = default)
    {
        var kayitlar = await raporlar.DersinRaporlariAsync(dersId, ct);
        var girilen = await sinavlar.SinavlarAsync(dersId, ct);
        var liste = new List<RaporDurumuDto>();
        foreach (var t in Turler.Where(t => girilen.Any(g => g.Tur == t)))
        {
            liste.Add(Dto(kayitlar.FirstOrDefault(r => r.Tur == RaporTuru.SinavAnalizi && r.SinavTuru == t), RaporTuru.SinavAnalizi, t, Neden(RaporTuru.SinavAnalizi, t, girilen)));
        }

        liste.Add(Dto(kayitlar.FirstOrDefault(r => r.Tur == RaporTuru.DonemDegerlendirmesi), RaporTuru.DonemDegerlendirmesi, null, Neden(RaporTuru.DonemDegerlendirmesi, null, girilen)));
        return liste;
    }

    public async Task<RaporDurumuDto> GonderAsync(Guid dersId, Guid kullaniciId, RaporGonderIstegi istek, CancellationToken ct = default)
    {
        if ((istek.Tur == RaporTuru.SinavAnalizi) != istek.SinavTuru.HasValue)
        {
            throw new IsKuraliHatasi("Sınav analizinde sınav türü seçilmelidir.");
        }

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        var girilen = await sinavlar.SinavlarAsync(dersId, ct);
        if (Neden(istek.Tur, istek.SinavTuru, girilen) is { } neden)
        {
            throw new IsKuraliHatasi(neden);
        }

        var kim = await kullanicilar.IdIleGetirAsync(kullaniciId, ct) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
        var rapor = (await raporlar.DersinRaporlariAsync(dersId, ct)).FirstOrDefault(r => r.Tur == istek.Tur && r.SinavTuru == istek.SinavTuru);
        if (rapor is null)
        {
            rapor = new RaporGonderimi(dersId, ders.BolumId, istek.Tur, istek.SinavTuru);
            raporlar.Ekle(rapor);
        }

        rapor.Gonder(kullaniciId, kim.AdSoyad, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(rapor, rapor.Tur, rapor.SinavTuru, null);
    }

    /// <param name="bolumId">Rotadaki bölüm (politika başkanın bölümü olduğunu denetledi); rapor başka bölümünse bulunamadı sayılır.</param>
    public async Task<GonderilenRaporDto> RevizyonIsteAsync(Guid bolumId, Guid raporId, Guid kullaniciId, RevizyonIstegi istek, CancellationToken ct = default)
    {
        var rapor = await raporlar.IdIleGetirAsync(raporId, ct);
        if (rapor is null || rapor.BolumId != bolumId)
        {
            throw new BulunamadiHatasi("Rapor bulunamadı.");
        }

        var kim = await kullanicilar.IdIleGetirAsync(kullaniciId, ct) ?? throw new BulunamadiHatasi("Kullanıcı bulunamadı.");
        rapor.RevizyonIste(kullaniciId, kim.AdSoyad, saat.GetUtcNow(), istek.Aciklama ?? string.Empty);
        await birimIs.KaydetAsync(ct);
        return (await Listele([rapor], ct)).Single();
    }

    /// <summary>Bölüm başkanı: kendi bölümü; Dekanlık (<paramref name="bolumId"/> boş): tümü. Yalnız Gönderildi durumundakiler.</summary>
    public async Task<IReadOnlyList<GonderilenRaporDto>> GonderilmislerAsync(Guid? bolumId, CancellationToken ct = default) =>
        await Listele(await raporlar.GonderilmislerAsync(bolumId, ct), ct);

    /// <summary>
    /// Raporun dayandığı veri değişti: o sınavın analizi ve (her sınav dönemi etkilediği için) dönem değerlendirmesi gönderilmişse
    /// Taslak'a döner. <paramref name="sinavTuru"/> boşsa yalnız dönem değerlendirmesi.
    /// </summary>
    public async Task TaslagaDondurAsync(Guid dersId, SinavTuru? sinavTuru, CancellationToken ct = default)
    {
        var degisti = false;
        foreach (var r in await raporlar.DersinRaporlariAsync(dersId, ct))
        {
            if (r.Tur == RaporTuru.DonemDegerlendirmesi || r.SinavTuru == sinavTuru)
            {
                degisti |= r.TaslagaDondur(saat.GetUtcNow(), DegisiklikNedeni);
            }
        }

        if (degisti)
        {
            await birimIs.KaydetAsync(ct);
        }
    }

    /// <summary>
    /// Eğitmeni ya da yardımcısı olmayan bölüm başkanı (kendi bölümü) ve Dekanlık, gönderilmiş raporu salt okunur açabilir.
    /// <paramref name="tur"/> boşsa dersin herhangi bir raporu gönderilmiş olması yeter (ders başlığı için).
    /// </summary>
    public async Task<bool> OkunabilirMiAsync(Guid dersId, Guid? bolumId, bool dekanlik, RaporTuru? tur, SinavTuru? sinavTuru, CancellationToken ct = default)
    {
        var liste = await raporlar.DersinRaporlariAsync(dersId, ct);
        return liste.Any(r => r.Durum == RaporDurumu.Gonderildi
            && (dekanlik || r.BolumId == bolumId)
            && (tur is null || (r.Tur == tur && r.SinavTuru == sinavTuru)));
    }

    private static string? Neden(RaporTuru tur, SinavTuru? sinavTuru, IReadOnlyList<DersSinavOzeti> girilen)
    {
        var tamamlanan = girilen.Where(g => g.Durum == SinavDurumu.Tamamlandi).Select(g => g.Tur).ToList();
        if (tur == RaporTuru.SinavAnalizi)
        {
            return tamamlanan.Contains(sinavTuru!.Value) ? null : "Sınav girişi tamamlanmadan analiz raporu gönderilemez.";
        }

        return DonemDegerlendirmeKurali.AcilabilirMi(tamamlanan) ? null : DonemDegerlendirmeKurali.KapaliAciklamasi;
    }

    private static RaporDurumuDto Dto(RaporGonderimi? r, RaporTuru tur, SinavTuru? sinavTuru, string? neden) => new(
        r?.Id,
        tur,
        sinavTuru,
        r?.Durum ?? RaporDurumu.Taslak,
        r?.GonderimTarihi,
        r?.RevizyonAciklamasi,
        neden,
        r?.Gecmis.OrderByDescending(g => g.Tarih).Select(g => new RaporGecmisiDto(g.Tarih, g.KullaniciAdi, g.Durum, g.Aciklama)).ToList() ?? []);

    private async Task<List<GonderilenRaporDto>> Listele(IReadOnlyList<RaporGonderimi> liste, CancellationToken ct)
    {
        var sonuc = new List<GonderilenRaporDto>();
        var gonderenler = (await kullanicilar.IdlerleGetirAsync(liste.Where(r => r.GonderenId is not null).Select(r => r.GonderenId!.Value).Distinct().ToList(), ct))
            .ToDictionary(k => k.Id, k => k.AdSoyad);
        foreach (var r in liste)
        {
            var ders = await dersler.GetirAsync(r.DersId, ct);
            if (ders is null)
            {
                continue;
            }

            var format = r.SinavTuru is { } t ? (await sinavlar.SinavlarAsync(ders.Id, ct)).FirstOrDefault(s => s.Tur == t)?.Format : null;
            sonuc.Add(new GonderilenRaporDto(
                r.Id,
                ders.Id,
                ders.Kod,
                ders.Ad,
                $"{ders.AkademikDonem!.Yil} {(ders.AkademikDonem.Donem == Donem.Guz ? "Güz" : "Bahar")}",
                r.BolumId,
                r.Tur,
                r.SinavTuru,
                format,
                r.GonderimTarihi ?? default,
                r.GonderenId is { } g ? gonderenler.GetValueOrDefault(g, string.Empty) : string.Empty));
        }

        return sonuc;
    }
}
