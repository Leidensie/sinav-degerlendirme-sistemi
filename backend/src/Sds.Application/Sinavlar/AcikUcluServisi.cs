using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Application.Puanlama;
using Sds.Application.PuanListesi;
using Sds.Application.Raporlama;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

/// <summary>
/// Açık uçlu sihirbazın 2. (Soru Sayısı) ve 3. (Not Yükleme) adımları (GEREKSINIMLER §8). Puanlar üç yoldan gelir: 1. adımdaki listeden
/// (<see cref="SinavDosyaServisi"/>), puan dosyasından / doldurulmuş şablondan (<see cref="YukleAsync"/>) ve tablodan elle
/// (<see cref="ElleYazAsync"/>). Kurallar Domain'dedir (<see cref="AcikUcluPuanKurali"/>, <c>Sinav.AcikUclu</c>).
/// </summary>
public class AcikUcluServisi(
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IPuanListesiOkuyucu puanListesiOkuyucu,
    IRaporOlusturucu<PuanSablonuVerisi> sablon,
    IBirimIs birimIs,
    TimeProvider saat)
{
    /// <summary>Okuyucunun satırı → puan girdisi: soru sütunları varsa onlar, SINAVNOTU her zaman (uyuşmazlık uyarısı için).</summary>
    public static PuanGirdisi Girdi(PuanSatiri s) =>
        new(s.OgrenciNo, new AcikUcluPuan(s.SoruPuanlari.Count > 0 ? s.SoruPuanlari : null, s.DosyaDegeri), s.SatirNo);

    // ---- Adım 2 ----

    public async Task<SoruYapisiDto> YapiGetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        YapiDto(await AcikUcluSinavAsync(dersId, tur, ct));

    public async Task<SoruYapisiDto> YapiKaydetAsync(Guid dersId, SinavTuru tur, SoruYapisiIstegi istek, CancellationToken ct = default)
    {
        var sinav = await AcikUcluSinavAsync(dersId, tur, ct);
        sinav.SoruYapisiniKaydet(istek.SoruSayisi, istek.MaksPuan, istek.DinamikPuan, istek.SoruPuanlari, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return YapiDto(sinav);
    }

    // ---- Adım 3 ----

    public async Task<NotYuklemeDto> TabloGetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        TabloDto(await AcikUcluSinavAsync(dersId, tur, ct));

    /// <summary>
    /// Puan dosyası ya da doldurulmuş şablon. Sınıf listesinde olmayan numaralar alınmaz ve raporlanır; dosyada puanı boş olan
    /// (ya da G, GR, GİRMEDİ, -) öğrenci girmedi olur. Puan sütunu bulunamazsa hiçbir şey yazılmaz, sütun seçtirilir.
    /// </summary>
    public async Task<PuanYuklemeSonucuDto> YukleAsync(
        Guid dersId, SinavTuru tur, Guid kullaniciId, int? degerSutunu, Stream icerik, CancellationToken ct = default)
    {
        var sinav = await AcikUcluSinavAsync(dersId, tur, ct);
        if (!sinav.DosyalarTamam)
        {
            throw new IsKuraliHatasi("Önce sınıf listesini yükleyin.");
        }

        var bayt = await SinavDosyaServisi.OkuAsync(icerik, ct);
        var okuma = await puanListesiOkuyucu.OkuAsync(
            new MemoryStream(bayt), PuanListesiSecenekleri.SinavPuani with { DegerSutunu = degerSutunu }, ct);
        if (okuma.SutunSecimiGerekli && okuma.BaslikSatiri is not null)
        {
            return new PuanYuklemeSonucuDto(true, okuma.Sutunlar, 0, 0, 0, [], okuma.Hatalar, okuma.Uyarilar, null);
        }

        if (okuma.Satirlar.Count == 0)
        {
            throw new IsKuraliHatasi(SinavDosyaServisi.OkunamadiMesaji("Dosyada okunabilir puan satırı yok.", okuma.Hatalar));
        }

        var listede = sinav.EtkinListe.Select(o => o.OgrenciNo).ToHashSet();
        var yazilacak = okuma.Satirlar.Where(s => listede.Contains(s.OgrenciNo)).Select(Girdi).ToList();
        var listedeOlmayan = okuma.Satirlar.Where(s => !listede.Contains(s.OgrenciNo))
            .Select(s => new YuklenmeyenSatirDto(s.SatirNo, s.OgrenciNo, s.AdSoyad))
            .ToList();
        var uyarilar = okuma.Uyarilar.ToList();
        if (listedeOlmayan.Count > 0)
        {
            uyarilar.Add(new DosyaMesaji(null,
                $"{listedeOlmayan.Count} satırın numarası sınıf listesinde yok; bu satırlar alınmadı: " +
                string.Join(", ", listedeOlmayan.Take(10).Select(s => $"{s.OgrenciNo} (satır {s.SatirNo})")) +
                (listedeOlmayan.Count > 10 ? " …" : ".")));
        }

        sinav.PuanlariYaz(yazilacak, PuanKaynagi.PuanDosyasi, kullaniciId, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return new PuanYuklemeSonucuDto(
            false,
            okuma.Sutunlar,
            yazilacak.Count(g => g.Puan.Girdi),
            yazilacak.Count(g => !g.Puan.Girdi),
            okuma.SoruSayisi,
            listedeOlmayan,
            okuma.Hatalar,
            uyarilar,
            TabloDto(sinav));
    }

    public async Task<NotYuklemeDto> ElleYazAsync(Guid dersId, SinavTuru tur, Guid kullaniciId, ElleNotIstegi istek, CancellationToken ct = default)
    {
        var sinav = await AcikUcluSinavAsync(dersId, tur, ct);
        var sorular = istek.SoruPuanlari is { } l && l.Any(p => p is not null) ? l : null;
        sinav.PuanlariYaz(
            [new PuanGirdisi(istek.OgrenciNo, new AcikUcluPuan(sorular, sorular is null ? istek.SinavNotu : null))],
            PuanKaynagi.Elle,
            kullaniciId,
            saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return TabloDto(sinav);
    }

    public Task<NotYuklemeDto> TamamlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.PuanlariTamamla(z), ct);

    public Task<NotYuklemeDto> SifirlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.PuanlariSifirla(z), ct);

    /// <summary>Sınıf listesindeki öğrencilerle dolu şablon: OGRENCINO, ADSOYAD, S1..Sn (soru sayısı girildiyse), SINAVNOTU.</summary>
    public async Task<RaporDosyasi> SablonAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await AcikUcluSinavAsync(dersId, tur, ct);
        if (!sinav.DosyalarTamam)
        {
            throw new IsKuraliHatasi("Önce sınıf listesini yükleyin.");
        }

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        return sablon.Olustur(new PuanSablonuVerisi(
            ders.Kod,
            DersSilmeKurali.SinavTuruAdi(tur),
            sinav.AnahtarTamam ? sinav.SoruSayisi ?? 0 : 0,
            sinav.EtkinListe.Select(o => (o.OgrenciNo, o.AdSoyad)).ToList()));
    }

    private async Task<NotYuklemeDto> DegistirAsync(Guid dersId, SinavTuru tur, Action<Sinav, DateTimeOffset> islem, CancellationToken ct)
    {
        var sinav = await AcikUcluSinavAsync(dersId, tur, ct);
        islem(sinav, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return TabloDto(sinav);
    }

    private async Task<Sinav> AcikUcluSinavAsync(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (!sinav.AcikUclu)
        {
            throw new IsKuraliHatasi("Bu işlem yalnızca açık uçlu sınavda yapılabilir.");
        }

        return sinav;
    }

    private static SoruYapisiDto YapiDto(Sinav s)
    {
        var kayitli = s.SoruSayisi is not null;
        var soru = s.SoruSayisi ?? Math.Clamp(s.OnerilenAcikSoruSayisi ?? 10, 1, CevapAnahtariKurali.SoruSayisiEnFazla);
        return new SoruYapisiDto(
            SinavEslemesi.Dto(s),
            soru,
            s.MaksPuan,
            s.DinamikPuan,
            kayitli ? s.SoruTamPuanlari : CevapAnahtariKurali.DinamikPuanlar(s.MaksPuan, soru),
            kayitli,
            s.AnahtarTamam,
            s.OnerilenAcikSoruSayisi);
    }

    private static NotYuklemeDto TabloDto(Sinav s)
    {
        var tablo = s.NotYuklemeTablosu();
        return new NotYuklemeDto(
            SinavEslemesi.Dto(s),
            s.AnahtarTamam,
            s.EslestirmeTamam,
            s.AnahtarTamam ? s.SoruSayisi ?? 0 : 0,
            s.MaksPuan,
            s.AnahtarTamam ? s.SoruTamPuanlari : [],
            tablo.Select(r => new NotYuklemeSatiriDto(
                r.Ogrenci.OgrenciNo,
                r.Ogrenci.AdSoyad,
                r.Girdi,
                r.Kayit?.Puan.Toplam,
                r.HamPuan,
                r.Kayit?.SinavNotu,
                r.Kayit?.Puan.SoruBazli == true ? r.Kayit.SoruPuanlari : null,
                r.Kayit?.Kaynak,
                r.Kayit?.SatirNo,
                r.Hatalar,
                r.Uyarilar)).ToList(),
            tablo.Count(r => r.Girdi),
            tablo.Count(r => r.Kayit?.Puan.SoruBazli == true),
            s.NotYuklemeHatalari());
    }
}
