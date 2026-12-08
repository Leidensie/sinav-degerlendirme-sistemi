using Sds.Domain.Dersler;
using Sds.Domain.OgrenmeCiktilari;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Domain.Notlandirma;

/// <summary>Dönem raporundaki bir sınavın kısa istatistikleri (o sınavın kendi düzeltilmiş puanlarından).</summary>
/// <param name="BasariOrani">Sınavın kendi geçme eşiğine (snapshot) göre.</param>
public record DonemSinavOzeti(SinavTuru Tur, SinavFormati Format, decimal MaksPuan, OzetIstatistik Ozet, decimal? BasariOrani);

/// <param name="Vize">100 üzerinden düzeltilmiş puan; girmediyse ya da listede yoksa boş.</param>
/// <param name="EksikListeler">Öğrencinin bulunmadığı ana sınav listeleri (vize ve final; final yoksa bütünleme).</param>
public record DonemOgrencisi(
    string OgrenciNo,
    string AdSoyad,
    decimal? Vize,
    decimal? Final,
    decimal? Butunleme,
    DonemNotu Not,
    decimal? Gano,
    IReadOnlyList<SinavTuru> EksikListeler);

/// <summary>Bir öğrenme çıktısının (katalog kimliğiyle) dönem düzeyindeki başarısı.</summary>
/// <param name="Sinavlar">Çıktının kullanıldığı her sınavdaki sınıf başarısı.</param>
/// <param name="Donem">Öğrenci bazında vize ve etkin sınav ağırlıklarıyla birleştirilmiş başarı.</param>
public record DonemCiktisi(Guid OgrenmeCiktisiId, string Aciklama, IReadOnlyDictionary<SinavTuru, CiktiBasarisi> Sinavlar, CiktiBasarisi Donem);

/// <param name="AgirlikliDagilim">Girenlerin ağırlıklı ortalamaları için 0–10 ... 90–100 aralıklarındaki öğrenci sayıları.</param>
public record DonemRaporu(
    DonemOzeti Ozet,
    IReadOnlyList<HarfSayisi> HarfDagilimi,
    IReadOnlyList<int> AgirlikliDagilim,
    IReadOnlyList<DonemSinavOzeti> Sinavlar,
    IReadOnlyList<DonemOgrencisi> Ogrenciler,
    IReadOnlyList<DonemCiktisi> Ciktilar);

/// <summary>
/// Dönem değerlendirmesinin hesabı (GEREKSINIMLER §9.4, §10), saf: tamamlanmış sınavlar + kural snapshot'ı + GANO'lar → rapor.
/// <list type="bullet">
/// <item>Öğrenciler: sınavların not tablolarının (göz ardı edilenler hariç) numaraya göre birleşimi.</item>
/// <item>Sınav puanı düzeltilmiş puandır, maks. puan 100 değilse 100'e ölçeklenir; girmeyen boş.</item>
/// <item>Hiçbir sınava girmeyen öğrenci FF / Kaldı olur ama "Sınavlara girmedi" diye ayrılır; Giren sayılmaz.</item>
/// <item>Harf dağılımı ve ağırlıklı puan dağılımı yalnız girenlerden.</item>
/// </list>
/// </summary>
public static class DonemHesabi
{
    private static readonly SinavTuru[] Sira = [SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme];

    public static DonemRaporu Hesapla(DonemKurallari kurallar, IReadOnlyCollection<Sinav> sinavlar, IReadOnlyDictionary<string, decimal> ganolar)
    {
        if (sinavlar.Any(s => s.Durum != SinavDurumu.Tamamlandi))
        {
            throw new ArgumentException("Dönem hesabına yalnız tamamlanmış sınavlar katılır.", nameof(sinavlar));
        }

        var y = kurallar.Yonetmelik;
        var turler = sinavlar.ToDictionary(s => s.Tur);
        var tablolar = Sira.Where(turler.ContainsKey).ToDictionary(t => t, t => turler[t].NotTablosu());
        var puanlar = tablolar.ToDictionary(
            x => x.Key,
            x => x.Value.ToDictionary(r => r.Ogrenci.OgrenciNo, r => r.Girdi ? HarfNotuKurali.YuzlukPuan(r.DuzeltilmisPuan, turler[x.Key].MaksPuan) : (decimal?)null));

        var anaTurler = new List<SinavTuru> { SinavTuru.Vize, turler.ContainsKey(SinavTuru.Final) ? SinavTuru.Final : SinavTuru.Butunleme }
            .Where(tablolar.ContainsKey)
            .ToList();

        var adlar = new Dictionary<string, string>();
        foreach (var r in tablolar.Values.SelectMany(t => t))
        {
            adlar.TryAdd(r.Ogrenci.OgrenciNo, r.Ogrenci.AdSoyad);
        }

        decimal? Puan(SinavTuru t, string no) => puanlar.TryGetValue(t, out var p) ? p.GetValueOrDefault(no) : null;

        var ogrenciler = adlar.Keys.Order(StringComparer.Ordinal).Select(no =>
        {
            var p = new DonemPuanlari(Puan(SinavTuru.Vize, no), Puan(SinavTuru.Final, no), Puan(SinavTuru.Butunleme, no));
            decimal? gano = ganolar.TryGetValue(no, out var g) ? g : null;
            return new DonemOgrencisi(
                no,
                adlar[no],
                p.Vize,
                p.Final,
                p.Butunleme,
                DonemNotuKurali.Hesapla(y, p, gano),
                gano,
                anaTurler.Where(t => !puanlar[t].ContainsKey(no)).ToList());
        }).ToList();

        var notlar = ogrenciler.Select(o => o.Not).ToList();
        var girenler = notlar.Where(n => !n.SinavlaraGirmedi).ToList();

        var sinavOzetleri = Sira.Where(turler.ContainsKey).Select(t =>
        {
            var s = turler[t];
            var girenPuanlari = tablolar[t].Where(r => r.Girdi).Select(r => r.DuzeltilmisPuan).ToList();
            return new DonemSinavOzeti(
                t,
                s.Format,
                s.MaksPuan,
                s.NotIstatistigi(),
                SinavAnalizKurali.BasariOrani(girenPuanlari, s.AnalizKurallari?.GecmeEsigi ?? y.GecmeEsigi));
        }).ToList();

        return new DonemRaporu(
            DonemNotuKurali.Ozet(notlar),
            HarfNotuKurali.Dagilim(y.HarfSemasi, girenler.Select(n => n.Harf)),
            SinavAnalizKurali.PuanDagilimi(girenler.Select(n => n.Agirlikli), 100),
            sinavOzetleri,
            ogrenciler,
            Ciktilar(kurallar, turler, ogrenciler));
    }

    private static List<DonemCiktisi> Ciktilar(DonemKurallari kurallar, Dictionary<SinavTuru, Sinav> turler, IReadOnlyList<DonemOgrencisi> ogrenciler)
    {
        // Her sınav için: katalog kimliği → (sınıf başarısı, öğrenci no → öğrenci başarısı).
        var sinavCiktilari = new Dictionary<SinavTuru, Dictionary<Guid, (CiktiBasarisi Sinif, Dictionary<string, decimal?> Ogrenciler)>>();
        foreach (var t in Sira.Where(turler.ContainsKey))
        {
            sinavCiktilari[t] = SinavCiktiBasarilari(turler[t]);
        }

        var kimlikler = Sira.Where(turler.ContainsKey)
            .SelectMany(t => turler[t].SiraliCiktilar.Select(c => c.OgrenmeCiktisiId))
            .Distinct()
            .ToList();

        return kimlikler.Select(id =>
        {
            // Metin: çıktıyı kullanan en son tamamlanan sınavdaki hali (snapshot).
            var aciklama = turler.Values
                .Where(s => s.Ciktilar.Any(c => c.OgrenmeCiktisiId == id))
                .OrderByDescending(s => s.TamamlanmaTarihi)
                .Select(s => s.Ciktilar.First(c => c.OgrenmeCiktisiId == id).Aciklama)
                .First();

            decimal? OgrenciBasarisi(SinavTuru t, string no) =>
                sinavCiktilari.TryGetValue(t, out var c) && c.TryGetValue(id, out var x) ? x.Ogrenciler.GetValueOrDefault(no) : null;

            var donemBasarilari = ogrenciler.Where(o => !o.Not.SinavlaraGirmedi).Select(o =>
            {
                var etkin = o.Not.EtkinSinav switch
                {
                    EtkinSinav.Final => OgrenciBasarisi(SinavTuru.Final, o.OgrenciNo),
                    EtkinSinav.Butunleme => OgrenciBasarisi(SinavTuru.Butunleme, o.OgrenciNo),
                    _ => null,
                };
                return DonemNotuKurali.CiktiBasarisi(kurallar.Yonetmelik, OgrenciBasarisi(SinavTuru.Vize, o.OgrenciNo), etkin);
            });

            return new DonemCiktisi(
                id,
                aciklama,
                sinavCiktilari.Where(x => x.Value.ContainsKey(id)).ToDictionary(x => x.Key, x => x.Value[id].Sinif),
                CiktiBasariKurali.Sinif(donemBasarilari, kurallar.CiktiEsigi));
        }).ToList();
    }

    private static Dictionary<Guid, (CiktiBasarisi, Dictionary<string, decimal?>)> SinavCiktiBasarilari(Sinav s)
    {
        var kurallar = s.AnalizKurallari ?? AnalizKurallari.Varsayilan;
        if (s.AcikUclu)
        {
            var a = s.AcikUcluAnaliz(kurallar);
            return a.Ciktilar.ToDictionary(
                c => c.Cikti.OgrenmeCiktisiId,
                c => (c.Basari, a.Ogrenciler.ToDictionary(o => o.Satir.Ogrenci.OgrenciNo, o => o.CiktiBasarilari[c.Cikti.Id])));
        }

        var b = s.Analiz(kurallar);
        return b.Ciktilar.ToDictionary(
            c => c.Cikti.OgrenmeCiktisiId,
            c => (c.Basari, b.Ogrenciler.ToDictionary(o => o.Satir.Ogrenci.OgrenciNo, o => o.CiktiBasarilari[c.Cikti.Id])));
    }
}
