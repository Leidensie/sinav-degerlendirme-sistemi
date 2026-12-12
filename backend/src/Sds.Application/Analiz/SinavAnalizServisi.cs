using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Analiz;

/// <summary>
/// Sınav Başarı Analiz Raporu (GEREKSINIMLER §9.1). Yalnızca tamamlanmış sınavda açılır ve sınava kopyalanmış eşikleri
/// (<see cref="Sinav.AnalizKurallari"/>) kullanır; yönetici eşikleri sonradan değiştirse de rapor değişmez. Hesaplar Domain'dedir.
/// </summary>
public class SinavAnalizServisi(
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IRaporOlusturucu<SinavAnalizRaporVerisi> rapor,
    IRaporOlusturucu<AcikUcluAnalizRaporVerisi> acikUcluRapor)
{
    public async Task<SinavAnaliziDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (sinav, ders) = await TamamlanmisAsync(dersId, tur, ct);
        if (sinav.AcikUclu)
        {
            throw new IsKuraliHatasi("Bu sınav açık uçlu; açık uçlu analiz raporunu açın.");
        }

        var a = sinav.Analiz(sinav.AnalizKurallari!);
        var sema = Sema(sinav);
        var harfler = a.Ogrenciler.ToDictionary(o => o.Satir.Ogrenci.OgrenciNo, o => HarfNotuKurali.Harf(sema, o.Satir.DuzeltilmisPuan, sinav.MaksPuan));
        var ciktiKodlari = a.Ciktilar.SelectMany(c => c.Cikti.Sorular.Select(s => (Soru: s, c.Cikti.Kod)))
            .ToLookup(x => x.Soru, x => x.Kod);

        return new SinavAnaliziDto(
            SinavEslemesi.Dto(sinav),
            Genel(ders, sinav),
            a.Kurallar,
            a.Ozet,
            a.BasariOrani,
            a.BasariliSayisi,
            a.PuanDagilimi,
            a.SoruAnaliziOgrenciSayisi,
            a.OptiksizGirenSayisi,
            a.Sorular.Select(s => new SoruAnaliziDto(
                s.SoruNo,
                s.Puan,
                s.OgrenciSayisi,
                s.DogruSayisi,
                s.DogruOrani,
                ciktiKodlari[s.SoruNo].ToList(),
                s.Siklar.Select(k => new SikDagilimiDto(
                    k.Kitapcik, k.KitapcikSoruNo, k.DogruSiklar, k.OgrenciSayisi, k.Sayilar.ToDictionary(x => x.Key.ToString(), x => x.Value))).ToList())).ToList(),
            a.Ciktilar.Select(CiktiDto).ToList(),
            a.Ogrenciler.Select(o => new OgrenciAnaliziDto(
                o.Satir.Ogrenci.OgrenciNo,
                o.Satir.Ogrenci.AdSoyad,
                o.Satir.Ogrenci.Kitapcik,
                o.Satir.ElleGirdi,
                o.Satir.HamPuan,
                o.Satir.DuzeltilmisPuan,
                o.Cevaplar?.Select(c => new CevapDto(c.SoruNo, c.KitapcikSoruNo, c.Verilen.ToString(), c.DogruSiklar, c.Dogru, c.Puan, c.Alinan)).ToList(),
                o.CiktiBasarilari,
                harfler[o.Satir.Ogrenci.OgrenciNo])).ToList(),
            sema,
            HarfNotuKurali.Dagilim(sema, harfler.Values));
    }

    public async Task<RaporDosyasi> ExcelAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        rapor.Olustur(new SinavAnalizRaporVerisi(await GetirAsync(dersId, tur, ct)));

    /// <summary>Açık Uçlu Sınav Analizi (GEREKSINIMLER §9.2). Hesaplar Domain'de (<c>Sinav.AcikUcluAnaliz</c>).</summary>
    public async Task<AcikUcluAnaliziDto> AcikUcluGetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var (sinav, ders) = await TamamlanmisAsync(dersId, tur, ct);
        if (!sinav.AcikUclu)
        {
            throw new IsKuraliHatasi("Bu sınav çoktan seçmeli; sınav başarı analiz raporunu açın.");
        }

        var a = sinav.AcikUcluAnaliz(sinav.AnalizKurallari!);
        var sema = Sema(sinav);
        var harfler = a.Ogrenciler.ToDictionary(o => o.Satir.Ogrenci.OgrenciNo, o => HarfNotuKurali.Harf(sema, o.Satir.DuzeltilmisPuan, sinav.MaksPuan));
        var ciktiKodlari = a.Ciktilar.SelectMany(c => c.Cikti.Sorular.Select(s => (Soru: s, c.Cikti.Kod))).ToLookup(x => x.Soru, x => x.Kod);
        return new AcikUcluAnaliziDto(
            SinavEslemesi.Dto(sinav),
            Genel(ders, sinav),
            a.Kurallar,
            a.Ozet,
            a.BasariOrani,
            a.BasariliSayisi,
            a.PuanDagilimi,
            a.SoruBazliOgrenciSayisi,
            a.SoruPuansizGirenSayisi,
            a.SoruBazliPuanYok,
            a.Sorular.Select(s => new AcikSoruAnaliziDto(s.SoruNo, s.TamPuan, s.OgrenciSayisi, s.Ortalama, s.BasariYuzdesi, ciktiKodlari[s.SoruNo].ToList()))
                .ToList(),
            a.Ciktilar.Select(CiktiDto).ToList(),
            a.Ogrenciler.Select(o => new AcikOgrenciAnaliziDto(
                o.Satir.Ogrenci.OgrenciNo,
                o.Satir.Ogrenci.AdSoyad,
                o.Satir.ElleGirdi,
                o.Satir.HamPuan,
                o.Satir.DuzeltilmisPuan,
                o.SoruPuanlari?.Select(p => p.Alinan).ToList(),
                o.CiktiBasarilari,
                harfler[o.Satir.Ogrenci.OgrenciNo])).ToList(),
            sema,
            HarfNotuKurali.Dagilim(sema, harfler.Values));
    }

    public async Task<RaporDosyasi> AcikUcluExcelAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        acikUcluRapor.Olustur(new AcikUcluAnalizRaporVerisi(await AcikUcluGetirAsync(dersId, tur, ct)));

    private async Task<(Sinav Sinav, Ders Ders)> TamamlanmisAsync(Guid dersId, SinavTuru tur, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (sinav.Durum != SinavDurumu.Tamamlandi || sinav.AnalizKurallari is null)
        {
            throw new IsKuraliHatasi("Sınav girişi henüz tamamlanmadı; analiz raporu sınav tamamlanınca açılır.");
        }

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        return (sinav, ders);
    }

    /// <summary>Sınava kopyalanan şema; Aşama 8'den önce tamamlanmış sınavlarda migration varsayılanı yazar.</summary>
    private static HarfNotuSemasi Sema(Sinav sinav) => sinav.HarfSemasi ?? HarfNotuSemasi.Varsayilan;

    private static GenelBilgiDto Genel(Ders ders, Sinav sinav) => new(
        ders.Kod,
        ders.Ad,
        ders.AkademikDonem?.Yil ?? string.Empty,
        ders.AkademikDonem?.Donem ?? default,
        sinav.Tur,
        sinav.Format,
        sinav.SoruSayisi ?? 0,
        sinav.MaksPuan,
        sinav.KitapcikSayisi,
        sinav.TamamlanmaTarihi,
        sinav.SinavTarihi,
        sinav.Degerlendirme);

    private static CiktiAnaliziDto CiktiDto(CiktiAnalizi c) => new(
        c.Cikti.Id,
        c.Cikti.OgrenmeCiktisiId,
        c.Cikti.Kod,
        c.Cikti.Aciklama,
        c.Cikti.Sorular,
        c.ToplamPuan,
        c.Basari.Ortalama,
        c.Basari.UlasanOrani,
        c.Basari.OgrenciSayisi,
        c.Basari.UlasanSayisi);
}
