using System.Globalization;
using Sds.Domain.Dersler;
using Sds.Domain.Kullanicilar;
using Sds.Domain.OgrenmeCiktilari;

namespace Sds.Application.DersAktarimi;

/// <summary>Sistemdeki bir ders (seçili akademik yıl, bölümün dersi).</summary>
public record MevcutDers(
    Guid Id, string Kod, string Ad, Donem Donem, int? Sinif, OgretimTuru? OgretimTuru, decimal? Kredi, decimal? Akts,
    IReadOnlyList<string> Egitmenler, IReadOnlyList<string> Yardimcilar);

/// <summary>Katalogdaki bir öğrenme çıktısı.</summary>
public record MevcutCikti(Guid Id, string DersKodu, int? Sira, string Metin);

/// <summary>Sistemdeki bir kullanıcı (tüm bölümler; e-posta tekil).</summary>
public record MevcutKisi(Guid Id, string AdSoyad, string Eposta, string PersonelNo, string? Unvan, Rol Roller, Guid? BolumId, bool Aktif);

/// <summary>Karşılaştırmanın gördüğü sistem durumu.</summary>
/// <param name="Donemler">Seçili yılın açılmış dönemleri ve durumları.</param>
public record MevcutDurum(
    Guid BolumId,
    string Yil,
    IReadOnlyList<MevcutDers> Dersler,
    IReadOnlyList<MevcutCikti> Ciktilar,
    IReadOnlyList<MevcutKisi> Kisiler,
    IReadOnlyDictionary<Donem, AkademikDonemDurumu> Donemler);

public enum DegisiklikDurumu
{
    Yeni = 1,
    Degisen = 2,
    Ayni = 3,

    /// <summary>Sistemde var, kaynakta yok. Bilgi içindir; aktarım hiçbir şeyi silmez.</summary>
    KaynaktaYok = 4,

    /// <summary>Uygulanamayacak (örn. dönemi açılmamış ya da kapatılmış); nedeni <c>Not</c>'ta.</summary>
    Atlandi = 5,
}

public record DersSatiri(
    int Satir, string Kod, string Ad, Donem Donem, int? Sinif, OgretimTuru? OgretimTuru, decimal? Kredi, decimal? Akts,
    DegisiklikDurumu Durum, IReadOnlyList<string> Farklar, string? Not, Guid? MevcutId);

public record CiktiSatiri(int Satir, string DersKodu, int? Sira, string Metin, DegisiklikDurumu Durum, string? EskiMetin, Guid? MevcutId);

public record PersonelSatiri(
    int Satir, string AdSoyad, string Eposta, string PersonelNo, string? Unvan, bool OgretimElemani, bool Yardimci,
    DegisiklikDurumu Durum, IReadOnlyList<string> Farklar, Guid? MevcutId);

public record AtamaSatiri(int Satir, string DersKodu, Donem? Donem, string Eposta, string AdSoyad, AtamaRolu Rol, DegisiklikDurumu Durum, string? Not);

public record DurumSayilari(int Yeni, int Degisen, int Ayni, int KaynaktaYok, int Atlandi);

public record AktarimKarsilastirmasi(
    IReadOnlyList<DersSatiri> Dersler,
    IReadOnlyList<CiktiSatiri> Ciktilar,
    IReadOnlyList<PersonelSatiri> Personel,
    IReadOnlyList<AtamaSatiri> Atamalar,
    IReadOnlyList<AktarimHatasi> Hatalar,
    IReadOnlyList<string> Uyarilar)
{
    public static DurumSayilari Say<T>(IEnumerable<T> satirlar, Func<T, DegisiklikDurumu> durum)
    {
        var d = satirlar.Select(durum).ToList();
        return new(
            d.Count(x => x == DegisiklikDurumu.Yeni),
            d.Count(x => x == DegisiklikDurumu.Degisen),
            d.Count(x => x == DegisiklikDurumu.Ayni),
            d.Count(x => x == DegisiklikDurumu.KaynaktaYok),
            d.Count(x => x == DegisiklikDurumu.Atlandi));
    }

    /// <summary>Uygulanacak bir şey var mı (yeni ya da değişen kayıt).</summary>
    public bool DegisiklikVar =>
        Dersler.Any(Degisir) || Ciktilar.Any(c => Degisir(c.Durum)) || Personel.Any(p => Degisir(p.Durum)) || Atamalar.Any(a => Degisir(a.Durum));

    private static bool Degisir(DersSatiri d) => Degisir(d.Durum);

    private static bool Degisir(DegisiklikDurumu d) => d is DegisiklikDurumu.Yeni or DegisiklikDurumu.Degisen;
}

/// <summary>
/// Kaynaktaki ders verisini sistemdekiyle karşılaştırır (GEREKSINIMLER-v2 §7): her kayıt yeni, değişen, aynı ya da (sistemde olup)
/// kaynakta olmayan diye işaretlenir. Saf fonksiyondur; uygulama <see cref="DersAktarimServisi"/>'nde. Aktarım hiçbir şeyi silmez,
/// kişilerden rol almaz ve atama kaldırmaz: "kaynakta yok" yalnız bilgidir.
/// </summary>
public static class AktarimKarsilastirici
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static AktarimKarsilastirmasi Karsilastir(DersVerisi kaynak, MevcutDurum mevcut)
    {
        var hatalar = new List<AktarimHatasi>(kaynak.Hatalar);
        var uyarilar = new List<string>();

        var dersler = Dersler(kaynak, mevcut, uyarilar);
        var ciktilar = Ciktilar(kaynak, mevcut, hatalar);
        var personel = Personel(kaynak, mevcut, hatalar, uyarilar);
        var atamalar = Atamalar(kaynak, mevcut, dersler, hatalar);
        return new(dersler, ciktilar, personel, atamalar, hatalar, uyarilar);
    }

    private static List<DersSatiri> Dersler(DersVerisi kaynak, MevcutDurum mevcut, List<string> uyarilar)
    {
        var sonuc = new List<DersSatiri>();
        var uyarilanDonem = new HashSet<Donem>();
        foreach (var k in kaynak.Dersler)
        {
            var m = mevcut.Dersler.FirstOrDefault(d => d.Kod == k.Kod && d.Donem == k.Donem);
            var farklar = m is null ? [] : DersFarklari(k, m);
            var durum = m is null ? DegisiklikDurumu.Yeni : farklar.Count > 0 ? DegisiklikDurumu.Degisen : DegisiklikDurumu.Ayni;
            string? not = null;
            if (durum != DegisiklikDurumu.Ayni && DonemSorunu(mevcut, k.Donem) is { } sorun)
            {
                durum = DegisiklikDurumu.Atlandi;
                not = sorun;
                if (uyarilanDonem.Add(k.Donem))
                {
                    uyarilar.Add($"{sorun}: bu dönemin yeni ya da değişen dersleri ve atamaları uygulanmaz (öğrenme çıktıları uygulanır).");
                }
            }

            sonuc.Add(new DersSatiri(k.Satir, k.Kod, k.Ad, k.Donem, k.Sinif, k.OgretimTuru, k.Kredi, k.Akts, durum, farklar, not, m?.Id));
        }

        foreach (var m in mevcut.Dersler.Where(m => !kaynak.Dersler.Any(k => k.Kod == m.Kod && k.Donem == m.Donem)))
        {
            sonuc.Add(new DersSatiri(0, m.Kod, m.Ad, m.Donem, m.Sinif, m.OgretimTuru, m.Kredi, m.Akts, DegisiklikDurumu.KaynaktaYok, [], null, m.Id));
        }

        return sonuc;
    }

    private static List<string> DersFarklari(KaynakDers k, MevcutDers m)
    {
        var f = new List<string>();
        if (k.Ad != m.Ad)
        {
            f.Add($"Ad: {m.Ad} → {k.Ad}");
        }

        if (k.Sinif is { } s && s != m.Sinif)
        {
            f.Add($"Sınıf: {Yaz(m.Sinif)} → {s}");
        }

        if (k.OgretimTuru is { } t && t != m.OgretimTuru)
        {
            f.Add($"Öğretim türü: {TurAdi(m.OgretimTuru)} → {TurAdi(t)}");
        }

        if (k.Kredi is { } kr && kr != m.Kredi)
        {
            f.Add($"Kredi: {Yaz(m.Kredi)} → {Yaz(kr)}");
        }

        if (k.Akts is { } a && a != m.Akts)
        {
            f.Add($"AKTS: {Yaz(m.Akts)} → {Yaz(a)}");
        }

        return f;
    }

    private static string? DonemSorunu(MevcutDurum mevcut, Donem donem)
    {
        var ad = $"{mevcut.Yil} {DonemAdi(donem)} dönemi";
        return mevcut.Donemler.TryGetValue(donem, out var durum)
            ? durum == AkademikDonemDurumu.Acik ? null : $"{ad} {(durum == AkademikDonemDurumu.Kapali ? "kapatılmış" : "arşivlenmiş")}"
            : $"{ad} henüz açılmamış (dönemi Dekanlık açar)";
    }

    private static List<CiktiSatiri> Ciktilar(DersVerisi kaynak, MevcutDurum mevcut, List<AktarimHatasi> hatalar)
    {
        var sonuc = new List<CiktiSatiri>();
        var kaynakKodlari = kaynak.Dersler.Select(d => d.Kod).ToHashSet();
        foreach (var grup in kaynak.Ciktilar.GroupBy(c => c.DersKodu))
        {
            if (!kaynakKodlari.Contains(grup.Key))
            {
                foreach (var c in grup)
                {
                    hatalar.Add(new AktarimHatasi(ExcelSayfalari.Ciktilar, c.Satir, $"{c.DersKodu} kodlu ders \"{ExcelSayfalari.Dersler}\" sayfasında yok."));
                }

                continue;
            }

            var eskiler = mevcut.Ciktilar.Where(c => c.DersKodu == grup.Key).ToList();
            var kullanilan = new HashSet<Guid>();
            foreach (var c in grup.OrderBy(c => c.Sira))
            {
                var metin = CiktiMetni.Denetle(c.Metin);
                var ayniSira = eskiler.FirstOrDefault(e => e.Sira == c.Sira);
                if (ayniSira is not null)
                {
                    kullanilan.Add(ayniSira.Id);
                    var ayni = ayniSira.Metin == metin;
                    sonuc.Add(new(c.Satir, c.DersKodu, c.Sira, metin, ayni ? DegisiklikDurumu.Ayni : DegisiklikDurumu.Degisen, ayni ? null : ayniSira.Metin, ayniSira.Id));
                    continue;
                }

                // Elle girilmiş (sırasız) aynı metinli çıktı: kimliği korunur, kaynaktaki sırası yazılır.
                var ayniMetin = eskiler.FirstOrDefault(e => e.Sira is null && !kullanilan.Contains(e.Id) && Esit(e.Metin, metin));
                if (ayniMetin is not null)
                {
                    kullanilan.Add(ayniMetin.Id);
                    sonuc.Add(new(c.Satir, c.DersKodu, c.Sira, metin, DegisiklikDurumu.Degisen, null, ayniMetin.Id));
                    continue;
                }

                sonuc.Add(new(c.Satir, c.DersKodu, c.Sira, metin, DegisiklikDurumu.Yeni, null, null));
            }

            sonuc.AddRange(eskiler.Where(e => !kullanilan.Contains(e.Id) && !grup.Any(c => c.Sira == e.Sira))
                .Select(e => new CiktiSatiri(0, e.DersKodu, e.Sira, e.Metin, DegisiklikDurumu.KaynaktaYok, null, e.Id)));
        }

        return sonuc;
    }

    private static List<PersonelSatiri> Personel(DersVerisi kaynak, MevcutDurum mevcut, List<AktarimHatasi> hatalar, List<string> uyarilar)
    {
        var sonuc = new List<PersonelSatiri>();
        var kisiler = mevcut.Kisiler.ToDictionary(k => k.Eposta);
        foreach (var p in kaynak.Personel)
        {
            if (!kisiler.TryGetValue(p.Eposta, out var m))
            {
                sonuc.Add(new(p.Satir, p.AdSoyad, p.Eposta, p.PersonelNo, p.Unvan, p.OgretimElemani, p.Yardimci, DegisiklikDurumu.Yeni, [], null));
                continue;
            }

            if (m.BolumId != mevcut.BolumId)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Personel, p.Satir,
                    $"{p.Eposta} başka bir bölüme ya da Dekanlığa kayıtlı; bu bölümün aktarımıyla değiştirilemez."));
                continue;
            }

            var f = new List<string>();
            if (p.AdSoyad != m.AdSoyad)
            {
                f.Add($"Ad soyad: {m.AdSoyad} → {p.AdSoyad}");
            }

            if (p.PersonelNo != m.PersonelNo)
            {
                f.Add($"Personel no: {m.PersonelNo} → {p.PersonelNo}");
            }

            if ((p.Unvan ?? string.Empty) != (m.Unvan ?? string.Empty))
            {
                f.Add($"Unvan: {m.Unvan ?? "–"} → {p.Unvan ?? "–"}");
            }

            if (p.OgretimElemani && (m.Roller & Rol.OgretimElemani) == 0)
            {
                f.Add("Öğretim Elemanı rolü eklenecek");
            }

            if (p.Yardimci && (m.Roller & Rol.Yardimci) == 0)
            {
                f.Add("Yardımcı rolü eklenecek");
            }

            if (!m.Aktif)
            {
                uyarilar.Add($"{m.AdSoyad} ({m.Eposta}) hesabı pasif; aktarım hesabı açmaz, gerekirse Bölüm Kullanıcıları ekranından aktifleştirin.");
            }

            sonuc.Add(new(p.Satir, p.AdSoyad, p.Eposta, p.PersonelNo, p.Unvan,
                p.OgretimElemani || (m.Roller & Rol.OgretimElemani) != 0, p.Yardimci || (m.Roller & Rol.Yardimci) != 0,
                f.Count > 0 ? DegisiklikDurumu.Degisen : DegisiklikDurumu.Ayni, f, m.Id));
        }

        var kaynakEpostalari = kaynak.Personel.Select(p => p.Eposta).ToHashSet();
        sonuc.AddRange(mevcut.Kisiler
            .Where(k => k.BolumId == mevcut.BolumId && k.Aktif && (k.Roller & (Rol.OgretimElemani | Rol.Yardimci)) != 0 && !kaynakEpostalari.Contains(k.Eposta))
            .OrderBy(k => k.AdSoyad, StringComparer.Create(Turkce, true))
            .Select(k => new PersonelSatiri(0, k.AdSoyad, k.Eposta, k.PersonelNo, k.Unvan, (k.Roller & Rol.OgretimElemani) != 0,
                (k.Roller & Rol.Yardimci) != 0, DegisiklikDurumu.KaynaktaYok, [], k.Id)));
        return sonuc;
    }

    private static List<AtamaSatiri> Atamalar(DersVerisi kaynak, MevcutDurum mevcut, List<DersSatiri> dersler, List<AktarimHatasi> hatalar)
    {
        var sonuc = new List<AtamaSatiri>();
        var kisiler = mevcut.Kisiler.ToDictionary(k => k.Eposta);
        var personel = kaynak.Personel.ToDictionary(p => p.Eposta);
        foreach (var a in kaynak.Atamalar)
        {
            var ders = dersler.FirstOrDefault(d => d.Kod == a.DersKodu && d.Durum != DegisiklikDurumu.KaynaktaYok);
            if (ders is null)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir, $"{a.DersKodu} kodlu ders \"{ExcelSayfalari.Dersler}\" sayfasında yok."));
                continue;
            }

            kisiler.TryGetValue(a.Eposta, out var kisi);
            personel.TryGetValue(a.Eposta, out var p);
            if (kisi is null && p is null)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir, $"{a.Eposta} ne \"{ExcelSayfalari.Personel}\" sayfasında ne de sistemde var."));
                continue;
            }

            if (kisi is not null && kisi.BolumId != mevcut.BolumId)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir, $"{a.Eposta} başka bir bölüme ya da Dekanlığa kayıtlı."));
                continue;
            }

            var ad = p?.AdSoyad ?? kisi!.AdSoyad;
            var ogretimElemani = (p?.OgretimElemani ?? false) || (kisi is not null && (kisi.Roller & Rol.OgretimElemani) != 0);
            var yardimci = (p?.Yardimci ?? false) || (kisi is not null && (kisi.Roller & Rol.Yardimci) != 0);
            if (a.Rol == AtamaRolu.OgretimElemani ? !ogretimElemani : !yardimci)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir,
                    $"{ad} için {RolAdi(a.Rol)} rolü yok; \"{ExcelSayfalari.Personel}\" sayfasında rolünü belirtin."));
                continue;
            }

            if (kaynak.Atamalar.Any(b => b != a && b.DersKodu == a.DersKodu && b.Eposta == a.Eposta && b.Rol != a.Rol))
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir, $"{ad} aynı derste hem öğretim elemanı hem yardımcı olamaz."));
                continue;
            }

            var mevcutDers = mevcut.Dersler.FirstOrDefault(d => d.Id == ders.MevcutId);
            var zatenVar = mevcutDers is not null && (a.Rol == AtamaRolu.OgretimElemani ? mevcutDers.Egitmenler : mevcutDers.Yardimcilar).Contains(a.Eposta);
            var digerRolde = mevcutDers is not null && (a.Rol == AtamaRolu.OgretimElemani ? mevcutDers.Yardimcilar : mevcutDers.Egitmenler).Contains(a.Eposta);
            if (digerRolde)
            {
                hatalar.Add(new AktarimHatasi(ExcelSayfalari.Atamalar, a.Satir,
                    $"{ad} {a.DersKodu} dersinde zaten {(a.Rol == AtamaRolu.OgretimElemani ? "yardımcı" : "öğretim elemanı")}; önce oradan çıkarın."));
                continue;
            }

            var durum = zatenVar ? DegisiklikDurumu.Ayni : ders.Durum == DegisiklikDurumu.Atlandi ? DegisiklikDurumu.Atlandi : DegisiklikDurumu.Yeni;
            sonuc.Add(new AtamaSatiri(a.Satir, a.DersKodu, ders.Donem, a.Eposta, ad, a.Rol, durum, durum == DegisiklikDurumu.Atlandi ? ders.Not : null));
        }

        // Kaynaktaki derslerin kaynakta olmayan atamaları (kaldırılmaz).
        var adlar = mevcut.Kisiler.ToDictionary(k => k.Eposta, k => k.AdSoyad);
        foreach (var d in dersler.Where(d => d.MevcutId is not null && d.Durum != DegisiklikDurumu.KaynaktaYok))
        {
            var m = mevcut.Dersler.First(x => x.Id == d.MevcutId);
            foreach (var (eposta, rol) in m.Egitmenler.Select(e => (e, AtamaRolu.OgretimElemani)).Concat(m.Yardimcilar.Select(y => (y, AtamaRolu.Yardimci))))
            {
                if (!kaynak.Atamalar.Any(a => a.DersKodu == d.Kod && a.Eposta == eposta && a.Rol == rol))
                {
                    sonuc.Add(new AtamaSatiri(0, d.Kod, d.Donem, eposta, adlar.GetValueOrDefault(eposta, eposta), rol, DegisiklikDurumu.KaynaktaYok, null));
                }
            }
        }

        return sonuc;
    }

    private static bool Esit(string a, string b) => string.Equals(CiktiMetni.Denetle(a), CiktiMetni.Denetle(b), StringComparison.Ordinal);

    private static string Yaz(int? x) => x?.ToString(Turkce) ?? "–";

    private static string Yaz(decimal? x) => x?.ToString("0.#", Turkce) ?? "–";

    public static string DonemAdi(Donem d) => d == Donem.Guz ? "Güz" : "Bahar";

    public static string RolAdi(AtamaRolu r) => r == AtamaRolu.OgretimElemani ? "Öğretim Elemanı" : "Yardımcı";

    public static string TurAdi(OgretimTuru? t) => t switch
    {
        OgretimTuru.NormalOgretim => "NÖ",
        OgretimTuru.IkinciOgretim => "İÖ",
        OgretimTuru.NormalVeIkinciOgretim => "NÖ+İÖ",
        _ => "–",
    };
}

/// <summary>Excel şablonunun sayfa adları (hata mesajları da bu adlarla konuşur).</summary>
public static class ExcelSayfalari
{
    public const string Dersler = "Dersler";
    public const string Ciktilar = "ÖğrenmeÇıktıları";
    public const string Personel = "Personel";
    public const string Atamalar = "DersAtamaları";
}
