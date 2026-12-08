using Sds.Application.Ayarlar;
using Sds.Application.Dersler;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Application.PuanListesi;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Puanlama;

/// <summary>
/// Sihirbazın 4. adımı (GEREKSINIMLER §7.4): ek not kalemleri, değerler (tek tek, toplu, Excel'den), elle düzeltme, özet istatistik
/// ve Excel'e aktarma. Hesaplar Domain'dedir (<see cref="Sinav.NotTablosu"/>); burası yalnızca yükler, kaydeder ve eşler.
/// </summary>
public class NotDuzenlemeServisi(
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IKullaniciDeposu kullanicilar,
    IPuanListesiOkuyucu puanListesiOkuyucu,
    IRaporOlusturucu<NotTablosuRaporVerisi> notTablosuRaporu,
    IRaporOlusturucu<EkNotSablonuVerisi> ekNotSablonu,
    SistemAyarlari ayarlar,
    IBirimIs birimIs,
    TimeProvider saat)
{
    public async Task<NotDuzenlemeDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        await DtoAsync(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct), ct);

    public Task<NotDuzenlemeDto> KalemEkleAsync(Guid dersId, SinavTuru tur, Guid kullaniciId, KalemIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EkNotKalemiEkle(istek.Ad, istek.Tur, istek.Agirlik, kullaniciId, z), ct);

    public Task<NotDuzenlemeDto> KalemGuncelleAsync(Guid dersId, SinavTuru tur, Guid kalemId, KalemIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EkNotKalemiGuncelle(kalemId, istek.Ad, istek.Tur, istek.Agirlik, z), ct);

    public Task<NotDuzenlemeDto> KalemSilAsync(Guid dersId, SinavTuru tur, Guid kalemId, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.EkNotKalemiSil(kalemId, z), ct);

    public Task<NotDuzenlemeDto> DegerleriYazAsync(
        Guid dersId, SinavTuru tur, Guid kalemId, Guid kullaniciId, DegerlerIstegi istek, CancellationToken ct = default)
    {
        if (istek.Degerler is not { Count: > 0 } degerler)
        {
            throw new IsKuraliHatasi("Değer girilecek öğrenci seçilmedi.");
        }

        return DegistirAsync(dersId, tur, (s, z) => s.EkNotDegerleriniYaz(kalemId, degerler.Select(d => (d.OgrenciNo, d.Deger)).ToList(), kullaniciId, z), ct);
    }

    public Task<NotDuzenlemeDto> ElleDuzeltAsync(Guid dersId, SinavTuru tur, Guid kullaniciId, ElleDuzeltIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.ElleDuzelt(istek.OgrenciNo, istek.Alan, istek.YeniPuan, istek.Aciklama, kullaniciId, z), ct);

    public Task<NotDuzenlemeDto> SifirlaAsync(Guid dersId, SinavTuru tur, Guid kullaniciId, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.NotDuzenlemeyiSifirla(kullaniciId, z), ct);

    public Task<NotDuzenlemeDto> TamamlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.NotDuzenlemeyiTamamla(z), ct);

    /// <summary>Öğrencinin elle düzeltme geçmişi (yeniden eskiye), tablodan kalkmış olsa da.</summary>
    public async Task<IReadOnlyList<ElleDuzeltmeDto>> GecmisAsync(Guid dersId, SinavTuru tur, string ogrenciNo, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        var kayitlar = sinav.ElleDuzeltmeler.Where(d => d.OgrenciNo == ogrenciNo).OrderByDescending(d => d.Sira).ToList();
        var adlar = (await kullanicilar.IdlerleGetirAsync(kayitlar.Select(k => k.KullaniciId).Distinct().ToList(), ct))
            .ToDictionary(k => k.Id, k => k.AdSoyad);
        return kayitlar
            .Select(k => new ElleDuzeltmeDto(
                k.Sira, k.Alan, k.EskiPuan, k.YeniPuan, k.HesaplananPuan, k.Aciklama, k.GirmeyeneGirildi, adlar.GetValueOrDefault(k.KullaniciId, "Bilinmeyen kullanıcı"), k.Tarih))
            .ToList();
    }

    /// <summary>
    /// Excel'den ek not yükleme (<c>OGRENCINO</c>, <c>ADSOYAD</c>, <c>SINAVNOTU</c>). Değerler hocanın seçtiği kaleme (mevcut ya da yeni)
    /// numaraya göre yazılır; listede olmayan, değeri boş ve okunamayan satırlar raporlanır. Hiçbir satır eşleşmezse bir şey yazılmaz
    /// (yeni kalem de açılmaz).
    /// </summary>
    public async Task<EkNotYuklemeSonucuDto> ExcelYukleAsync(
        Guid dersId, SinavTuru tur, Guid kullaniciId, EkNotYuklemeIstegi istek, Stream icerik, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (!sinav.EslestirmeTamam)
        {
            throw new IsKuraliHatasi(sinav.AcikUclu ? "Önce not yükleme adımını tamamlayın." : "Önce veri eşleştirme adımını tamamlayın.");
        }

        var mevcut = istek.KalemId is { } id
            ? sinav.EkNotKalemleri.FirstOrDefault(k => k.Id == id) ?? throw new IsKuraliHatasi("Not kalemi bulunamadı.")
            : null;
        var kalemTuru = mevcut?.Tur ?? istek.YeniKalemTuru ?? throw new IsKuraliHatasi("Değerlerin yazılacağı kalemi seçin ya da yeni kalemin türünü belirtin.");
        if (mevcut is null)
        {
            // Dosya okunmadan önce yeni kalemin adı ve ağırlığı denetlenir.
            EkNotKurali.AdDenetle(istek.YeniKalemAdi);
            EkNotKurali.AgirlikDenetle(kalemTuru, istek.YeniKalemAgirligi);
        }

        var (enAz, enFazla) = EkNotKurali.DegerAraligi(kalemTuru, sinav.MaksPuan);
        var bayt = await SinavDosyaServisi.OkuAsync(icerik, ct);
        var okuma = await puanListesiOkuyucu.OkuAsync(
            new MemoryStream(bayt), PuanListesiSecenekleri.EkNot with { EnAz = enAz, EnFazla = enFazla, DegerSutunu = istek.DegerSutunu }, ct);

        if (okuma.SutunSecimiGerekli && okuma.BaslikSatiri is not null)
        {
            return new EkNotYuklemeSonucuDto(true, okuma.Sutunlar, mevcut?.Id, mevcut?.Ad, 0, 0, [], 0, okuma.Hatalar, okuma.Uyarilar, null);
        }

        if (okuma.Satirlar.Count == 0)
        {
            throw new IsKuraliHatasi(SinavDosyaServisi.OkunamadiMesaji("Dosyada okunabilir not satırı yok.", okuma.Hatalar));
        }

        var tablodaki = sinav.NotOgrencileri.ToDictionary(o => o.OgrenciNo);
        var yazilacak = okuma.Satirlar.Where(s => s.Puan is not null && tablodaki.ContainsKey(s.OgrenciNo)).ToList();
        var listedeOlmayan = okuma.Satirlar.Where(s => !tablodaki.ContainsKey(s.OgrenciNo))
            .Select(s => new YuklenmeyenSatirDto(s.SatirNo, s.OgrenciNo, s.AdSoyad))
            .ToList();
        if (yazilacak.Count == 0)
        {
            throw new IsKuraliHatasi(
                "Dosyadaki numaraların hiçbiri bu sınavın listesindeki bir öğrenciyle eşleşmedi ya da değerleri boş. Doğru dosyayı seçtiğinizden emin olun.");
        }

        var zaman = saat.GetUtcNow();
        var kalem = mevcut ?? sinav.EkNotKalemiEkle(istek.YeniKalemAdi!, kalemTuru, istek.YeniKalemAgirligi, kullaniciId, zaman);
        sinav.EkNotDegerleriniYaz(kalem.Id, yazilacak.Select(s => (s.OgrenciNo, s.Puan)).ToList(), kullaniciId, zaman);
        await birimIs.KaydetAsync(ct);

        var girenler = sinav.NotTablosu().Where(s => s.Girdi).Select(s => s.Ogrenci.OgrenciNo).ToHashSet();
        return new EkNotYuklemeSonucuDto(
            false,
            okuma.Sutunlar,
            kalem.Id,
            kalem.Ad,
            yazilacak.Count,
            yazilacak.Count(s => !girenler.Contains(s.OgrenciNo)),
            listedeOlmayan,
            okuma.Satirlar.Count(s => s.Puan is null && tablodaki.ContainsKey(s.OgrenciNo)),
            okuma.Hatalar,
            okuma.Uyarilar,
            await DtoAsync(sinav, ct));
    }

    public async Task<RaporDosyasi> ExcelAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        return notTablosuRaporu.Olustur(new NotTablosuRaporVerisi(ders.Kod, ders.Ad, DersSilmeKurali.SinavTuruAdi(tur), await DtoAsync(sinav, ct)));
    }

    public async Task<RaporDosyasi> SablonAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (ders, sinav) = await DersVeSinavAsync(dersId, tur, ct);
        return ekNotSablonu.Olustur(new EkNotSablonuVerisi(ders.Kod, DersSilmeKurali.SinavTuruAdi(tur), (await DtoAsync(sinav, ct)).Ogrenciler));
    }

    private async Task<(Ders Ders, Sinav Sinav)> DersVeSinavAsync(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (!sinav.EslestirmeTamam)
        {
            throw new IsKuraliHatasi(sinav.AcikUclu ? "Önce not yükleme adımını tamamlayın." : "Önce veri eşleştirme adımını tamamlayın.");
        }

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        return (ders, sinav);
    }

    private async Task<NotDuzenlemeDto> DegistirAsync(Guid dersId, SinavTuru tur, Action<Sinav, DateTimeOffset> islem, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        islem(sinav, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return await DtoAsync(sinav, ct);
    }

    /// <summary>Harf sütunu: tamamlanmış sınavda sınavın şeması (snapshot), taslakta yönetmeliğin güncel şeması.</summary>
    private async Task<NotDuzenlemeDto> DtoAsync(Sinav s, CancellationToken ct) =>
        Dto(s, s.HarfSemasi ?? (await ayarlar.NotlandirmaYonetmeligiAsync(ct)).HarfSemasi);

    private static NotDuzenlemeDto Dto(Sinav s, HarfNotuSemasi sema)
    {
        var hazir = s.EslestirmeTamam;
        var kalemler = s.SiraliKalemler.Select(k =>
        {
            var (enAz, enFazla) = EkNotKurali.DegerAraligi(k.Tur, s.MaksPuan);
            return new EkNotKalemiDto(k.Id, k.Ad, k.Tur, k.Agirlik, k.Sira, enAz, enFazla, k.Degerler.Count);
        }).ToList();
        var satirlar = hazir
            ? s.NotTablosu().Select(r => new NotSatiriDto(
                r.Ogrenci.Id,
                r.Ogrenci.OgrenciNo,
                r.Ogrenci.AdSoyad,
                r.Ogrenci.Durum,
                r.Girdi,
                r.ElleGirdi,
                r.Ogrenci.Kitapcik,
                r.HesaplananHam,
                r.HamPuan,
                r.Kalemler,
                r.HesaplananDuzeltilmis,
                r.DuzeltilmisPuan,
                r.Girdi && r.HamDuzeltmesi is not null,
                r.Girdi && r.DuzeltilmisDuzeltmesi is not null,
                r.HamDegisti,
                r.DuzeltilmisDegisti,
                r.Girdi ? HarfNotuKurali.Harf(sema, r.DuzeltilmisPuan, s.MaksPuan) : null)).ToList()
            : [];

        return new NotDuzenlemeDto(
            SinavEslemesi.Dto(s),
            hazir,
            s.NotDuzenlemeTamam,
            s.MaksPuan,
            kalemler,
            s.AgirlikToplami,
            satirlar,
            hazir ? s.NotIstatistigi() : OzetIstatistik.Hesapla(0, []),
            hazir ? s.TablodaOlmayanNumaralar() : [],
            hazir ? s.Ogrenciler.Count(o => o.Durum == OgrenciDurumu.GozArdi) : 0,
            sema);
    }
}
