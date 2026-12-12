using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Application.Puanlama;
using Sds.Application.PuanListesi;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Sinavlar;

namespace Sds.Application.DonemDegerlendirme;

/// <summary>
/// Dönem değerlendirmesi (GEREKSINIMLER §9.4, §10). Rapor ilk açıldığında o anki notlandırma kuralları dersin dönem kaydına
/// kopyalanır (snapshot); sonraki açılışlar bu kopyayı kullanır, yönetici kuralları değiştirse de rapor değişmez. Hoca
/// "Güncel kurallarla yeniden hesapla" ile kopyayı yeniler. Notlar her açılışta tamamlanmış sınavlardan okunur; hesap Domain'dedir
/// (<see cref="DonemHesabi"/>).
/// </summary>
public class DonemDegerlendirmeServisi(
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IDonemDegerlendirmesiDeposu donemler,
    SistemAyarlari ayarlar,
    IBirimIs birimIs,
    TimeProvider saat,
    IRaporOlusturucu<DonemExcelVerisi> excel)
{
    public async Task<DonemDegerlendirmeDto> GetirAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var (ders, tumSinavlar) = await AcikAsync(dersId, ct);
        var kayit = await KayitAsync(dersId, kullaniciId, ct);
        return await RaporAsync(ders, tumSinavlar, kayit, ct);
    }

    /// <summary>
    /// Dönem Excel'i (GEREKSINIMLER §9.4): Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları. Rapordaki değerler aynen
    /// yazılır; her sınavın harfi dönem kaydındaki (snapshot) şemayla 100 üzerinden puana verilir.
    /// </summary>
    public async Task<RaporDosyasi> ExcelAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var rapor = await GetirAsync(dersId, kullaniciId, ct);
        var sema = rapor.Kurallar.Yonetmelik.HarfSemasi;
        var harfler = rapor.Ogrenciler.ToDictionary(
            o => o.OgrenciNo,
            o => (IReadOnlyDictionary<SinavTuru, string>)new (SinavTuru Tur, decimal? Puan)[] { (SinavTuru.Vize, o.Vize), (SinavTuru.Final, o.Final), (SinavTuru.Butunleme, o.Butunleme) }
                .Where(x => x.Puan is not null)
                .ToDictionary(x => x.Tur, x => HarfNotuKurali.Harf(sema, x.Puan!.Value)));
        return excel.Olustur(new DonemExcelVerisi(rapor, harfler));
    }

    /// <summary>Kural snapshot'ını yönetmeliğin güncel haliyle yeniler.</summary>
    public async Task<DonemDegerlendirmeDto> YenidenHesaplaAsync(Guid dersId, Guid kullaniciId, CancellationToken ct = default)
    {
        var (ders, tumSinavlar) = await AcikAsync(dersId, ct);
        var kayit = await KayitAsync(dersId, kullaniciId, ct);
        kayit.KurallariGuncelle(await GuncelKurallarAsync(ct), kullaniciId, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return await RaporAsync(ders, tumSinavlar, kayit, ct);
    }

    private async Task<DonemKurallari> GuncelKurallarAsync(CancellationToken ct) =>
        new(await ayarlar.NotlandirmaYonetmeligiAsync(ct), (await ayarlar.AnalizKurallariAsync(ct)).CiktiEsigi);

    /// <summary>Dönem kaydı yoksa güncel kurallar kopyalanarak oluşturulur (snapshot ilk açılışta alınır).</summary>
    private async Task<DonemDegerlendirmesi> KayitAsync(Guid dersId, Guid kullaniciId, CancellationToken ct)
    {
        if (await donemler.GetirAsync(dersId, ct) is { } kayit)
        {
            return kayit;
        }

        kayit = new DonemDegerlendirmesi(dersId, await GuncelKurallarAsync(ct), kullaniciId, saat.GetUtcNow());
        donemler.Ekle(kayit);
        await birimIs.KaydetAsync(ct);
        return kayit;
    }

    private async Task<(Ders Ders, IReadOnlyList<Sinav> Sinavlar)> AcikAsync(Guid dersId, CancellationToken ct)
    {
        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        var tumu = await sinavlar.DersinSinavlariAsync(dersId, ct);
        if (!DonemDegerlendirmeKurali.AcilabilirMi(Tamamlananlar(tumu).Select(s => s.Tur)))
        {
            throw new IsKuraliHatasi(DonemDegerlendirmeKurali.KapaliAciklamasi);
        }

        return (ders, tumu);
    }

    private static List<Sinav> Tamamlananlar(IEnumerable<Sinav> sinavlar) => sinavlar.Where(s => s.Durum == SinavDurumu.Tamamlandi).ToList();

    private async Task<DonemDegerlendirmeDto> RaporAsync(Ders ders, IReadOnlyList<Sinav> tumSinavlar, DonemDegerlendirmesi kayit, CancellationToken ct)
    {
        var r = DonemHesabi.Hesapla(kayit.Kurallar, Tamamlananlar(tumSinavlar));
        var guncel = await GuncelKurallarAsync(ct);

        var uyarilar = tumSinavlar.Where(s => s.Durum != SinavDurumu.Tamamlandi)
            .OrderBy(s => s.Tur)
            .Select(s => $"{DersSilmeKurali.SinavTuruAdi(s.Tur)} sınavı tamamlanmadığı (taslak) için dönem değerlendirmesine katılmadı.")
            .ToList();
        var eksik = r.Ogrenciler.Count(o => o.EksikListeler.Count > 0);
        if (eksik > 0)
        {
            uyarilar.Add($"{eksik} öğrenci yalnızca bazı sınav listelerinde var; bulunmadığı sınav 0 sayıldı. Listede \"Eksik liste\" filtresiyle görebilirsiniz.");
        }

        return new DonemDegerlendirmeDto(
            new DonemDersBilgisiDto(ders.Id, ders.Kod, ders.Ad, ders.AkademikDonem?.Yil ?? string.Empty, ders.AkademikDonem?.Donem ?? default),
            kayit.Kurallar,
            kayit.KuralTarihi,
            !kayit.Kurallar.AyniMi(guncel),
            r.Ozet,
            r.HarfDagilimi,
            r.AgirlikliDagilim,
            r.Sinavlar.Select(s => new DonemSinavOzetiDto(
                s.Tur, s.Format, s.MaksPuan, s.Ozet, s.BasariOrani, tumSinavlar.FirstOrDefault(x => x.Tur == s.Tur)?.SinavTarihi)).ToList(),
            r.Ogrenciler.Select(o => new DonemOgrencisiDto(
                o.OgrenciNo,
                o.AdSoyad,
                o.Vize,
                o.Final,
                o.Butunleme,
                o.Not.Etkin,
                o.Not.EtkinSinav,
                o.Not.Agirlikli,
                o.Not.Harf,
                o.Not.Durum,
                o.Not.SinavlaraGirmedi,
                o.EksikListeler)).ToList(),
            r.Ciktilar.Select((c, i) => new DonemCiktisiDto(
                c.OgrenmeCiktisiId,
                $"ÖÇ{i + 1}",
                c.Aciklama,
                c.Sinavlar.OrderBy(x => x.Key).Select(x => new DonemCiktiSinavDto(x.Key, x.Value.Ortalama, x.Value.UlasanOrani, x.Value.OgrenciSayisi)).ToList(),
                c.Donem.Ortalama,
                c.Donem.UlasanOrani,
                c.Donem.OgrenciSayisi,
                c.Donem.UlasanSayisi)).ToList(),
            uyarilar);
    }
}
