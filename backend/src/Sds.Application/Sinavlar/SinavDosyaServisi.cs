using Sds.Application.Ayarlar;
using Sds.Application.Optik;
using Sds.Application.Ortak;
using Sds.Application.SinifListesi;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

/// <summary>
/// Sihirbazın 1. adımı (GEREKSINIMLER §7.1): optik dosyası ve 1–2 sınıf listesi. Dosya yüklenirken ayrıştırılır;
/// hatalı satırlar satır numarasıyla gösterilir ama dosyayı reddettirmez (karar verildi). Hiç kayıt okunamazsa dosya alınmaz.
/// </summary>
public class SinavDosyaServisi(
    ISinavDeposu sinavlar,
    IOptikParser optikParser,
    ISinifListesiOkuyucu sinifListesiOkuyucu,
    SistemAyarlari ayarlar,
    IBirimIs birimIs,
    TimeProvider saat)
{
    private const int GosterilecekHataSayisi = 3;

    public async Task<DosyalarDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        await DtoAsync(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct), ct);

    public async Task<DosyalarDto> OptikYukleAsync(
        Guid dersId, SinavTuru tur, Guid kullaniciId, string dosyaAdi, Stream icerik, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var bayt = await OkuAsync(icerik, ct);
        var format = await ayarlar.OptikFormatAsync(ct);
        var sonuc = await optikParser.AyristirAsync(new MemoryStream(bayt), format, ct);
        if (sonuc.Kayitlar.Count == 0)
        {
            throw new IsKuraliHatasi(OkunamadiMesaji("Optik dosyasında okunabilir kayıt yok.", sonuc.Hatalar));
        }

        var kodlar = await ayarlar.SinavTuruKodlariAsync(ct);
        var uyarilar = sonuc.Uyarilar
            .Concat(kodlar.UyusmazlikUyarilari(sonuc.Kayitlar.Select(k => k.SinavTuru), sinav.Tur).Select(m => new DosyaMesaji(null, m)))
            .ToList();

        var zaman = saat.GetUtcNow();
        var dosya = new SinavDosyasi(
            sinav.Id, DosyaTuru.Optik, 1, dosyaAdi, bayt.Length, kullaniciId, zaman, sonuc.Hatalar, uyarilar, sonuc.Kodlama, sonuc.HataliSatirlar);
        sinav.OptikYukle(
            dosya,
            format,
            sonuc.SoruSayisi,
            sonuc.Kayitlar.Select(k =>
                new SinavOptikKaydi(sinav.Id, k.SatirNo, k.OgrenciNo, k.NumaraBos, k.AdSoyad, k.Kitapcik, k.SinavTuru, k.Cevaplar)),
            zaman);
        sinavlar.IcerikEkle(new SinavDosyaIcerigi(dosya.Id, bayt));
        await birimIs.KaydetAsync(ct);
        return await DtoAsync(sinav, ct);
    }

    public async Task<DosyalarDto> SinifListesiYukleAsync(
        Guid dersId, SinavTuru tur, Guid kullaniciId, string dosyaAdi, Stream icerik, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var bayt = await OkuAsync(icerik, ct);
        var sonuc = await sinifListesiOkuyucu.OkuAsync(new MemoryStream(bayt), ct);
        if (sonuc.Ogrenciler.Count == 0)
        {
            throw new IsKuraliHatasi(OkunamadiMesaji("Sınıf listesinde okunabilir öğrenci yok.", sonuc.Hatalar));
        }

        var sira = sinav.SiradakiListeNo;
        var dosya = new SinavDosyasi(
            sinav.Id, DosyaTuru.SinifListesi, sira, dosyaAdi, bayt.Length, kullaniciId, saat.GetUtcNow(), sonuc.Hatalar, sonuc.Uyarilar);
        sinav.SinifListesiEkle(
            dosya,
            sonuc.Ogrenciler.Select(o => new SinavListeOgrencisi(sinav.Id, sira, o.SatirNo, o.OgrenciNo, o.AdSoyad)),
            dosya.YuklemeTarihi);
        sinavlar.IcerikEkle(new SinavDosyaIcerigi(dosya.Id, bayt));
        await birimIs.KaydetAsync(ct);
        return await DtoAsync(sinav, ct);
    }

    public Task<DosyalarDto> OptikSilAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.OptikSil(z), ct);

    public Task<DosyalarDto> SinifListesiSilAsync(Guid dersId, SinavTuru tur, int sira, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.SinifListesiSil(sira, z), ct);

    public Task<DosyalarDto> SifirlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.DosyalariSifirla(z), ct);

    private async Task<DosyalarDto> DegistirAsync(Guid dersId, SinavTuru tur, Action<Sinav, DateTimeOffset> islem, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        islem(sinav, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return await DtoAsync(sinav, ct);
    }

    internal static async Task<byte[]> OkuAsync(Stream icerik, CancellationToken ct)
    {
        using var bellek = new MemoryStream();
        await icerik.CopyToAsync(bellek, ct);
        if (bellek.Length == 0)
        {
            throw new IsKuraliHatasi("Dosya boş.");
        }

        if (bellek.Length > SinavDosyasi.EnBuyukBoyut)
        {
            throw new IsKuraliHatasi($"Dosya en fazla {SinavDosyasi.EnBuyukBoyut / 1024 / 1024} MB olabilir.");
        }

        return bellek.ToArray();
    }

    internal static string OkunamadiMesaji(string baslik, IReadOnlyList<DosyaMesaji> hatalar) =>
        string.Join(" ", new[] { baslik }.Concat(hatalar.Take(GosterilecekHataSayisi).Select(h => h.ToString()))
            .Concat(hatalar.Count > GosterilecekHataSayisi ? [$"(toplam {hatalar.Count} hata)"] : []));

    private async Task<DosyalarDto> DtoAsync(Sinav s, CancellationToken ct)
    {
        var optik = s.OptikDosyasi;
        var birlesim = s.ListeBirlesimi();
        return new DosyalarDto(
            SinavEslemesi.Dto(s),
            optik is null
                ? null
                : new OptikDosyaDto(
                    optik.DosyaAdi,
                    optik.Boyut,
                    optik.YuklemeTarihi,
                    optik.Kodlama,
                    s.OptikKayitlari.Count,
                    s.OnerilenSoruSayisi ?? 0,
                    s.OptikKayitlari.Count(k => k.NumaraBos),
                    s.OptikKayitlari.Count(k => k.AnahtarSatiri),
                    optik.Hatalar,
                    optik.Uyarilar),
            s.SinifListeleri.Select(d => new SinifListesiDosyaDto(
                d.Sira, d.DosyaAdi, d.Boyut, d.YuklemeTarihi, s.ListeOgrencileri.Count(o => o.DosyaSira == d.Sira), d.Hatalar, d.Uyarilar)).ToList(),
            Sinav.SinifListesiEnFazla,
            birlesim.Hatalar,
            birlesim.Uyarilar,
            birlesim.Kayitlar.Count,
            s.DosyalarTamam,
            await ayarlar.OptikFormatAsync(ct));
    }
}
