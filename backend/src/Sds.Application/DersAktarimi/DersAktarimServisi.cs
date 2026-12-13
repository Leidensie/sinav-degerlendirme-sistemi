using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Sds.Application.Dersler;
using Sds.Application.IslemKayitlari;
using Sds.Application.Kullanicilar;
using Sds.Application.Kurum;
using Sds.Application.OgrenmeCiktilari;
using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.OgrenmeCiktilari;

namespace Sds.Application.DersAktarimi;

/// <param name="EpostaGerekenler">E-postasız kaynakta (Bologna sitesi) bölümde eşleşmeyen hocalar; bunlara hesap açılmaz.</param>
/// <param name="EslesenHoca">E-postasız kaynakta bölümdeki bir kullanıcıyla eşleşen hoca sayısı.</param>
/// <param name="ParmakIzi">Uygulanacak değişikliklerin özeti; uygularken aynı olmalı (önizlemeden sonra veri değiştiyse reddedilir).</param>
public record AktarimOnizlemesiDto(
    string Kaynak,
    string DosyaAdi,
    string Yil,
    IReadOnlyList<DersSatiri> Dersler,
    IReadOnlyList<CiktiSatiri> Ciktilar,
    IReadOnlyList<PersonelSatiri> Personel,
    IReadOnlyList<AtamaSatiri> Atamalar,
    IReadOnlyList<AktarimHatasi> Hatalar,
    IReadOnlyList<string> Uyarilar,
    AktarimSayilari Sayilar,
    bool Uygulanabilir,
    string ParmakIzi,
    IReadOnlyList<EpostaGerekenHoca> EpostaGerekenler,
    int EslesenHoca);

public record AktarimSayilari(DurumSayilari Dersler, DurumSayilari Ciktilar, DurumSayilari Personel, DurumSayilari Atamalar);

/// <param name="SifreListesi">Açılan hesapların geçici şifreleri (Excel, base64). Sunucuda saklanmaz; yalnız bu yanıtta gelir.</param>
public record AktarimSonucuDto(AktarimSayilari Sayilar, int AcilanHesap, string? SifreListesi, string? SifreListesiDosyaAdi);

/// <summary>
/// Bölüm başkanının ders verisi aktarımı (GEREKSINIMLER-v2 §7): kaynak okunur, sistemle karşılaştırılır, önizlenir; bölüm başkanı onaylayınca
/// dersler, öğrenme çıktıları, hesaplar ve ders atamaları tek işlemde uygulanır. Hiçbir şey silinmez. Açılan hesapların geçici şifreleri
/// yalnız uygulama yanıtındaki tek seferlik Excel'de döner (sunucuda saklanmaz).
/// </summary>
public class DersAktarimServisi(
    IEnumerable<IDersVeriKaynagi> kaynaklar,
    IDersVeriSablonu sablon,
    IGeciciSifreListesi sifreListesi,
    IDersDeposu dersler,
    IAkademikDonemDeposu donemler,
    IOgrenmeCiktisiDeposu ciktilar,
    IKullaniciDeposu kullanicilar,
    IKurumDeposu kurum,
    BolumServisi bolumServisi,
    DersServisi dersServisi,
    IslemBaglami baglam,
    IBirimIs birimIs,
    TimeProvider saat)
{
    public const string EksikEpostaDosyaAdi = "Bologna_Ders_Verisi_Eksik_Epostalar.xlsx";

    /// <summary>Kodu verilen kaynak (<see cref="DersVeriKaynaklari"/>); aynı kodla birden çok kayıt varsa sonuncusu (DI kuralı).</summary>
    public IDersVeriKaynagi Kaynak(string kod) =>
        kaynaklar.LastOrDefault(k => k.Kod == kod) ?? throw new IsKuraliHatasi($"\"{kod}\" ders veri kaynağı tanımlı değil.");

    /// <summary>Excel şablonunu okur ve sistemle karşılaştırır.</summary>
    public async Task<AktarimOnizlemesiDto> OnizleAsync(Guid bolumId, string? yil, Stream icerik, string dosyaAdi, CancellationToken ct = default)
    {
        var excel = Kaynak(DersVeriKaynaklari.Excel);
        var veri = await excel.OkuAsync(new DersKaynagiIstegi(icerik, dosyaAdi), null, ct);
        var (k, _, _) = await HazirlaAsync(bolumId, yil, veri, excel.Ad, dosyaAdi, ct);
        return k;
    }

    public async Task<AktarimSonucuDto> UygulaAsync(
        Guid bolumId, string? yil, Stream icerik, string dosyaAdi, string? parmakIzi, Guid yapanId, CancellationToken ct = default)
    {
        var excel = Kaynak(DersVeriKaynaklari.Excel);
        var veri = await excel.OkuAsync(new DersKaynagiIstegi(icerik, dosyaAdi), null, ct);
        return await UygulaAsync(bolumId, yil, veri, excel.Ad, dosyaAdi, parmakIzi, yapanId, ct);
    }

    /// <summary>Bologna sitesinden okuma isteği: bölümün ve fakültesinin adıyla (program bunlardan bulunur).</summary>
    public async Task<DersKaynagiIstegi> BolognaIstegiAsync(Guid bolumId, bool secmeliDersler, CancellationToken ct = default)
    {
        var bolum = await kurum.BolumAsync(bolumId, ct) ?? throw new BulunamadiHatasi("Bölüm bulunamadı.");
        var fakulte = await kurum.FakulteAsync(ct);
        return new DersKaynagiIstegi(BolumId: bolumId, BolumAdi: bolum.Ad, FakulteAdi: fakulte?.Ad, SecmeliDersler: secmeliDersler);
    }

    /// <summary>Önceden okunmuş veriyi (örn. Bologna sitesinden) sistemle karşılaştırır.</summary>
    public async Task<AktarimOnizlemesiDto> OnizleAsync(
        Guid bolumId, string? yil, DersVerisi veri, string kaynakAdi, string etiket, CancellationToken ct = default)
    {
        var (k, _, _) = await HazirlaAsync(bolumId, yil, veri, kaynakAdi, etiket, ct);
        return k;
    }

    /// <summary>"Eksik e-postaları Excel ile tamamla": okunan veri, eşleşen hocalar e-postalarıyla, eşleşmeyenler e-postası boş.</summary>
    public async Task<RaporDosyasi> EksikEpostaSablonuAsync(Guid bolumId, DersVerisi veri, CancellationToken ct = default)
    {
        var kisiler = (await kullanicilar.TumuAsync(ct))
            .Select(k => new MevcutKisi(k.Id, k.AdSoyad, k.Eposta, k.PersonelNo, k.Unvan, k.Roller, k.BolumId, k.Aktif)).ToList();
        return sablon.Doldurulmus(HocaEslestirici.SablonVerisi(HocaEslestirici.Eslestir(veri, bolumId, kisiler)), EksikEpostaDosyaAdi);
    }

    public async Task<AktarimSonucuDto> UygulaAsync(
        Guid bolumId, string? yil, DersVerisi veri, string kaynakAdi, string etiket, string? parmakIzi, Guid yapanId, CancellationToken ct = default)
    {
        var (onizleme, karsilastirma, durum) = await HazirlaAsync(bolumId, yil, veri, kaynakAdi, etiket, ct);
        if (onizleme.Hatalar.Count > 0)
        {
            throw new IsKuraliHatasi($"Kaynakta {onizleme.Hatalar.Count} hata var; önizlemedeki hataları düzeltip kaynağı yeniden okuyun.");
        }

        if (!onizleme.Uygulanabilir)
        {
            throw new IsKuraliHatasi("Uygulanacak bir değişiklik yok: sistem kaynakla aynı.");
        }

        if (!string.Equals(parmakIzi, onizleme.ParmakIzi, StringComparison.Ordinal))
        {
            throw new IsKuraliHatasi("Önizlemeden sonra sistemdeki veriler ya da kaynak değişti. Kaynağı yeniden okuyup önizlemeyi kontrol edin.");
        }

        var zaman = saat.GetUtcNow();
        var acilanlar = await PersoneliUygulaAsync(bolumId, karsilastirma, ct);
        await CiktilariUygulaAsync(karsilastirma, yapanId, zaman, ct);
        var yeniDersler = await DersleriUygulaAsync(bolumId, durum.Yil, karsilastirma, yapanId, zaman, ct);
        await AtamalariUygulaAsync(bolumId, durum.Yil, karsilastirma, yeniDersler, acilanlar, yapanId, zaman, ct);
        await birimIs.KaydetAsync(ct);

        var s = onizleme.Sayilar;
        baglam.Ekle($"{onizleme.Kaynak} ({onizleme.DosyaAdi}), {durum.Yil}: ders {s.Dersler.Yeni} yeni / {s.Dersler.Degisen} değişen, " +
            $"çıktı {s.Ciktilar.Yeni} yeni / {s.Ciktilar.Degisen} değişen, hesap {acilanlar.Count} açıldı, atama {s.Atamalar.Yeni}");

        if (acilanlar.Count == 0)
        {
            return new AktarimSonucuDto(s, 0, null, null);
        }

        var bolumAdi = (await kurum.BolumAsync(bolumId, ct))?.Ad ?? "Bölüm";
        var dosya = sifreListesi.Olustur(bolumAdi, zaman, acilanlar.Values.Select(a => a.Satir).ToList());
        return new AktarimSonucuDto(s, acilanlar.Count, Convert.ToBase64String(dosya.Icerik), dosya.DosyaAdi);
    }

    private async Task<(AktarimOnizlemesiDto Onizleme, AktarimKarsilastirmasi Karsilastirma, MevcutDurum Durum)> HazirlaAsync(
        Guid bolumId, string? yil, DersVerisi veri, string kaynakAdi, string etiket, CancellationToken ct)
    {
        var secili = string.IsNullOrWhiteSpace(yil) ? dersServisi.Guncel().Yil.ToString() : AkademikYil.Ayristir(yil).ToString();
        var durum = await DurumAsync(bolumId, secili, veri, ct);
        var eslestirme = HocaEslestirici.Eslestir(veri, bolumId, durum.Kisiler);
        var k = AktarimKarsilastirici.Karsilastir(eslestirme.Veri, durum);
        var uyarilar = (veri.Uyarilar ?? []).Concat(k.Uyarilar).ToList();
        var sayilar = new AktarimSayilari(
            AktarimKarsilastirmasi.Say(k.Dersler, x => x.Durum),
            AktarimKarsilastirmasi.Say(k.Ciktilar, x => x.Durum),
            AktarimKarsilastirmasi.Say(k.Personel, x => x.Durum),
            AktarimKarsilastirmasi.Say(k.Atamalar, x => x.Durum));
        var dto = new AktarimOnizlemesiDto(
            kaynakAdi, Path.GetFileName(etiket), secili, k.Dersler, k.Ciktilar, k.Personel, k.Atamalar, k.Hatalar, uyarilar, sayilar,
            k.Hatalar.Count == 0 && k.DegisiklikVar, ParmakIzi(secili, k), eslestirme.EpostaGerekenler, eslestirme.EslesenHoca);
        return (dto, k, durum);
    }

    private async Task<MevcutDurum> DurumAsync(Guid bolumId, string yil, DersVerisi veri, CancellationToken ct)
    {
        var bolumDersleri = await dersler.BolumunDersleriAsync(bolumId, yil, ct);
        var kisiler = await kullanicilar.TumuAsync(ct);
        var epostalar = kisiler.ToDictionary(k => k.Id, k => k.Eposta);
        string Eposta(Guid id) => epostalar.GetValueOrDefault(id, string.Empty);
        var kodlar = veri.Dersler.Select(d => d.Kod).Distinct().ToList();
        var katalog = await ciktilar.DersKodlarininCiktilariAsync(kodlar, ct);
        var donemDurumlari = (await donemler.TumuAsync(ct)).Where(d => d.Yil == yil).ToDictionary(d => d.Donem, d => d.Durum);

        return new MevcutDurum(
            bolumId,
            yil,
            bolumDersleri.Select(d => new MevcutDers(
                d.Id, d.Kod, d.Ad, d.AkademikDonem?.Donem ?? default, d.Sinif, d.OgretimTuru, d.Kredi, d.Akts,
                d.Egitmenler.Select(e => Eposta(e.KullaniciId)).ToList(),
                d.Yardimcilar.Select(y => Eposta(y.KullaniciId)).ToList())).ToList(),
            katalog.Select(c => new MevcutCikti(c.Id, c.DersKodu, c.Sira, c.Aciklama)).ToList(),
            kisiler.Select(k => new MevcutKisi(k.Id, k.AdSoyad, k.Eposta, k.PersonelNo, k.Unvan, k.Roller, k.BolumId, k.Aktif)).ToList(),
            donemDurumlari);
    }

    /// <returns>Açılan hesaplar: e-posta → (kullanıcı, şifre listesi satırı).</returns>
    private async Task<Dictionary<string, (Kullanici Kullanici, GeciciSifreSatiri Satir)>> PersoneliUygulaAsync(
        Guid bolumId, AktarimKarsilastirmasi k, CancellationToken ct)
    {
        var acilanlar = new Dictionary<string, (Kullanici, GeciciSifreSatiri)>();
        foreach (var p in k.Personel.Where(p => p.Durum == DegisiklikDurumu.Yeni))
        {
            var roller = (p.OgretimElemani ? Rol.OgretimElemani : Rol.Yok) | (p.Yardimci ? Rol.Yardimci : Rol.Yok);
            var (kullanici, sifre) = await bolumServisi.HesapAcAsync(p.AdSoyad, p.Eposta, p.PersonelNo, p.Unvan, roller, bolumId, ct);
            acilanlar[kullanici.Eposta] = (kullanici, new GeciciSifreSatiri(kullanici.AdSoyad, kullanici.Eposta, kullanici.PersonelNo, RolMetni(roller), sifre));
        }

        var degisenler = k.Personel.Where(p => p.Durum == DegisiklikDurumu.Degisen).ToList();
        var mevcut = (await kullanicilar.IdlerleGetirAsync(degisenler.Select(p => p.MevcutId!.Value).ToList(), ct)).ToDictionary(x => x.Id);
        foreach (var p in degisenler)
        {
            var kullanici = mevcut[p.MevcutId!.Value];
            kullanici.BilgileriGuncelle(p.AdSoyad, p.PersonelNo, p.Unvan);
            var roller = kullanici.Roller | (p.OgretimElemani ? Rol.OgretimElemani : Rol.Yok) | (p.Yardimci ? Rol.Yardimci : Rol.Yok);
            if (roller != kullanici.Roller)
            {
                kullanici.RolleriDegistir(roller);
            }
        }

        return acilanlar;
    }

    private async Task CiktilariUygulaAsync(AktarimKarsilastirmasi k, Guid yapanId, DateTimeOffset zaman, CancellationToken ct)
    {
        var degisenler = k.Ciktilar.Where(c => c.Durum == DegisiklikDurumu.Degisen).ToList();
        var mevcut = (await ciktilar.IdlerleGetirAsync(degisenler.Select(c => c.MevcutId!.Value).ToList(), ct)).ToDictionary(c => c.Id);
        foreach (var c in degisenler)
        {
            var cikti = mevcut[c.MevcutId!.Value];
            cikti.MetniGuncelle(c.Metin, zaman);
            cikti.SiraAta(c.Sira!.Value, zaman);
        }

        foreach (var c in k.Ciktilar.Where(c => c.Durum == DegisiklikDurumu.Yeni))
        {
            var cikti = new OgrenmeCiktisi(c.DersKodu, c.Metin, yapanId, zaman);
            cikti.SiraAta(c.Sira!.Value, zaman);
            ciktilar.Ekle(cikti);
        }
    }

    /// <returns>Yeni açılan dersler: (kod, dönem) → ders.</returns>
    private async Task<Dictionary<(string, Donem), Ders>> DersleriUygulaAsync(
        Guid bolumId, string yil, AktarimKarsilastirmasi k, Guid yapanId, DateTimeOffset zaman, CancellationToken ct)
    {
        var mevcut = (await dersler.BolumunDersleriAsync(bolumId, yil, ct)).ToDictionary(d => d.Id);
        foreach (var d in k.Dersler.Where(d => d.Durum == DegisiklikDurumu.Degisen))
        {
            var ders = mevcut[d.MevcutId!.Value];
            ders.Guncelle(d.Ad, d.OgretimTuru ?? ders.OgretimTuru, d.Sinif ?? ders.Sinif);
            ders.KredileriGuncelle(d.Kredi ?? ders.Kredi, d.Akts ?? ders.Akts);
        }

        var yeniler = new Dictionary<(string, Donem), Ders>();
        foreach (var d in k.Dersler.Where(d => d.Durum == DegisiklikDurumu.Yeni))
        {
            var donem = await donemler.GetirAsync(yil, d.Donem, ct)
                ?? throw new IsKuraliHatasi($"{yil} {AktarimKarsilastirici.DonemAdi(d.Donem)} dönemi bulunamadı.");
            donem.DersEklenebilirMi();
            var ders = new Ders(d.Kod, d.Ad, bolumId, donem.Id, d.OgretimTuru, d.Sinif, yapanId, zaman);
            ders.KredileriGuncelle(d.Kredi, d.Akts);
            dersler.Ekle(ders);
            yeniler[(d.Kod, d.Donem)] = ders;
        }

        return yeniler;
    }

    private async Task AtamalariUygulaAsync(
        Guid bolumId,
        string yil,
        AktarimKarsilastirmasi k,
        Dictionary<(string, Donem), Ders> yeniDersler,
        Dictionary<string, (Kullanici Kullanici, GeciciSifreSatiri Satir)> acilanlar,
        Guid yapanId,
        DateTimeOffset zaman,
        CancellationToken ct)
    {
        var yeni = k.Atamalar.Where(a => a.Durum == DegisiklikDurumu.Yeni).ToList();
        if (yeni.Count == 0)
        {
            return;
        }

        var mevcutDersler = (await dersler.BolumunDersleriAsync(bolumId, yil, ct)).ToDictionary(d => (d.Kod, d.AkademikDonem!.Donem));
        var kisiler = (await kullanicilar.BolumunKullanicilariAsync(bolumId, ct)).ToDictionary(x => x.Eposta);
        foreach (var a in yeni)
        {
            var anahtar = (a.DersKodu, a.Donem!.Value);
            var ders = yeniDersler.GetValueOrDefault(anahtar) ?? mevcutDersler[anahtar];
            var kisi = acilanlar.TryGetValue(a.Eposta, out var acilan) ? acilan.Kullanici : kisiler[a.Eposta];
            if (a.Rol == AtamaRolu.OgretimElemani)
            {
                ders.EgitmenEkle(kisi.Id);
            }
            else
            {
                ders.YardimciEkle(kisi.Id, yapanId, zaman);
            }
        }
    }

    private static string RolMetni(Rol r) => string.Join(", ", new[]
    {
        (r & Rol.OgretimElemani) != 0 ? "Öğretim Elemanı" : null,
        (r & Rol.Yardimci) != 0 ? "Yardımcı" : null,
    }.OfType<string>());

    private static string ParmakIzi(string yil, AktarimKarsilastirmasi k)
    {
        // Yalnız uygulanacak değişiklikler: aynı / kaynakta yok satırları sonucu etkilemez.
        static bool Degisir(DegisiklikDurumu d) => d is DegisiklikDurumu.Yeni or DegisiklikDurumu.Degisen;
        var ozet = new
        {
            yil,
            dersler = k.Dersler.Where(d => Degisir(d.Durum)).Select(d => new { d.Kod, d.Donem, d.Durum, d.Ad, d.Sinif, d.OgretimTuru, d.Kredi, d.Akts, d.MevcutId }),
            ciktilar = k.Ciktilar.Where(c => Degisir(c.Durum)).Select(c => new { c.DersKodu, c.Sira, c.Metin, c.Durum, c.MevcutId }),
            personel = k.Personel.Where(p => Degisir(p.Durum)).Select(p => new { p.Eposta, p.AdSoyad, p.PersonelNo, p.Unvan, p.OgretimElemani, p.Yardimci, p.Durum }),
            atamalar = k.Atamalar.Where(a => Degisir(a.Durum)).Select(a => new { a.DersKodu, a.Donem, a.Eposta, a.Rol }),
        };
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ozet))))[..32];
    }
}
