using Sds.Application.Dersler;
using Sds.Application.Ortak;
using Sds.Application.Raporlama;
using Sds.Application.Sinavlar;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Analiz;

/// <summary>
/// Sınav Başarı Analiz Raporu (GEREKSINIMLER §9.1). Yalnızca tamamlanmış sınavda açılır ve sınava kopyalanmış eşikleri
/// (<see cref="Sinav.AnalizKurallari"/>) kullanır; yönetici eşikleri sonradan değiştirse de rapor değişmez. Hesaplar Domain'dedir.
/// </summary>
public class SinavAnalizServisi(ISinavDeposu sinavlar, IDersDeposu dersler, IRaporOlusturucu<SinavAnalizRaporVerisi> rapor)
{
    public async Task<SinavAnaliziDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        if (sinav.Durum != SinavDurumu.Tamamlandi || sinav.AnalizKurallari is null)
        {
            throw new IsKuraliHatasi("Sınav girişi henüz tamamlanmadı; analiz raporu sınav tamamlanınca açılır.");
        }

        if (sinav.Format != SinavFormati.CoktanSecmeli)
        {
            throw new IsKuraliHatasi("Açık uçlu sınav analizi henüz hazır değil.");
        }

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        var a = sinav.Analiz(sinav.AnalizKurallari);
        var ciktiKodlari = a.Ciktilar.SelectMany(c => c.Cikti.Sorular.Select(s => (Soru: s, c.Cikti.Kod)))
            .ToLookup(x => x.Soru, x => x.Kod);

        return new SinavAnaliziDto(
            SinavEslemesi.Dto(sinav),
            new GenelBilgiDto(
                ders.Kod,
                ders.Ad,
                ders.AkademikDonem?.Yil ?? string.Empty,
                ders.AkademikDonem?.Donem ?? default,
                sinav.Tur,
                sinav.Format,
                sinav.SoruSayisi ?? 0,
                sinav.MaksPuan,
                sinav.KitapcikSayisi,
                sinav.TamamlanmaTarihi),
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
            a.Ciktilar.Select(c => new CiktiAnaliziDto(
                c.Cikti.Id,
                c.Cikti.OgrenmeCiktisiId,
                c.Cikti.Kod,
                c.Cikti.Aciklama,
                c.Cikti.Sorular,
                c.ToplamPuan,
                c.Basari.Ortalama,
                c.Basari.UlasanOrani,
                c.Basari.OgrenciSayisi,
                c.Basari.UlasanSayisi)).ToList(),
            a.Ogrenciler.Select(o => new OgrenciAnaliziDto(
                o.Satir.Ogrenci.OgrenciNo,
                o.Satir.Ogrenci.AdSoyad,
                o.Satir.Ogrenci.Kitapcik,
                o.Satir.ElleGirdi,
                o.Satir.HamPuan,
                o.Satir.DuzeltilmisPuan,
                o.Cevaplar?.Select(c => new CevapDto(c.SoruNo, c.KitapcikSoruNo, c.Verilen.ToString(), c.DogruSiklar, c.Dogru, c.Puan, c.Alinan)).ToList(),
                o.CiktiBasarilari)).ToList());
    }

    public async Task<RaporDosyasi> ExcelAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        rapor.Olustur(new SinavAnalizRaporVerisi(await GetirAsync(dersId, tur, ct)));
}
