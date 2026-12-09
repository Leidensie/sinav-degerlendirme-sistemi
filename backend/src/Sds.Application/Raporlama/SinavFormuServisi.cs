using Sds.Application.Analiz;
using Sds.Application.Dersler;
using Sds.Application.Kullanicilar;
using Sds.Application.Ortak;
using Sds.Application.Sinavlar;
using Sds.Domain.Dersler;
using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;
using Sds.Domain.Raporlama;

namespace Sds.Application.Raporlama;

/// <param name="OgretimElemanlari">Dersin eğitmenleri ("Unvan Ad Soyad").</param>
/// <param name="GrupSayisi">Kitapçık (grup) sayısı; açık uçluda 1.</param>
/// <param name="Liste">Not tablosundaki tüm öğrenciler (girmeyenler dahil), öğrenci numarasına göre sıralı.</param>
/// <param name="Ciktilar">Sınavın öğrenme çıktıları ve başarıları (§7.6).</param>
/// <param name="EkKalemler">Düzeltilmiş puana katılan ek not kalemleri (Liste sayfasındaki açıklama için).</param>
/// <param name="ElleDuzeltilenSayisi">Düzeltilmiş puanı elle girilen (sınava girmiş) öğrenci sayısı.</param>
public record SinavFormuVerisi(
    GenelBilgiDto Genel,
    OgretimTuru? OgretimTuru,
    int? Sinif,
    IReadOnlyList<string> OgretimElemanlari,
    int GrupSayisi,
    decimal CiktiEsigi,
    ZorlukEsikleri ZorlukEsikleri,
    SinavFormuHesabi Hesap,
    IReadOnlyList<FormOgrencisi> Liste,
    IReadOnlyList<CiktiAnaliziDto> Ciktilar,
    IReadOnlyList<FormEkKalemi> EkKalemler,
    int ElleDuzeltilenSayisi);

/// <param name="Agirlik">Ağırlıklı notta yüzde; ek puanda boş.</param>
public record FormEkKalemi(string Ad, EkNotTuru Tur, decimal? Agirlik);

/// <summary>
/// Resmi "TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu" (GEREKSINIMLER §9.3), iki sınav formatında da.
/// Analiz raporunun verisini (sınava kopyalanmış eşiklerle) kullanır; formun hesapları Domain'de (<see cref="SinavFormuKurali"/>).
/// Çoktan seçmelide soru puanı öğrencinin kendi kitapçığındaki puandır ve A numarasına göre sıralanır; zorluk doğru oranına göre.
/// Açık uçluda zorluk ortalama puanın tam puana oranına göre.
/// </summary>
public class SinavFormuServisi(
    SinavAnalizServisi analiz,
    ISinavDeposu sinavlar,
    IDersDeposu dersler,
    IKullaniciDeposu kullanicilar,
    IRaporOlusturucu<SinavFormuVerisi> rapor)
{
    public async Task<SinavFormuVerisi> VeriAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        GenelBilgiDto genel;
        decimal ciktiEsigi;
        IReadOnlyList<decimal> soruPuanlari;
        IReadOnlyList<decimal?> basarilar;
        IReadOnlyList<CiktiAnaliziDto> ciktilar;
        Dictionary<string, IReadOnlyList<decimal>?> soruBazli;

        if (sinav.AcikUclu)
        {
            var a = await analiz.AcikUcluGetirAsync(dersId, tur, ct);
            (genel, ciktiEsigi, ciktilar) = (a.Genel, a.Kurallar.CiktiEsigi, a.Ciktilar);
            soruPuanlari = a.Sorular.Select(s => s.TamPuan).ToList();
            basarilar = a.Sorular.Select(s => s.BasariYuzdesi).ToList();
            soruBazli = a.Ogrenciler.ToDictionary(o => o.OgrenciNo, o => o.SoruPuanlari);
        }
        else
        {
            var a = await analiz.GetirAsync(dersId, tur, ct);
            (genel, ciktiEsigi, ciktilar) = (a.Genel, a.Kurallar.CiktiEsigi, a.Ciktilar);
            soruPuanlari = a.Sorular.Select(s => s.Puan).ToList();
            basarilar = a.Sorular.Select(s => s.DogruOrani).ToList();
            soruBazli = a.Ogrenciler.ToDictionary(
                o => o.OgrenciNo,
                o => (IReadOnlyList<decimal>?)o.Cevaplar?.OrderBy(c => c.SoruNo).Select(c => c.Alinan).ToList());
        }

        var tablo = sinav.NotTablosu();
        var liste = tablo
            .Select(s => new FormOgrencisi(
                s.Ogrenci.OgrenciNo,
                s.Ogrenci.AdSoyad,
                // Girmedi görünüp yalnız düzeltilmiş puanı elle girilen öğrencinin ham puanı yoktur (-1).
                s.Girdi && s.HamPuan >= 0 ? s.HamPuan : null,
                s.Girdi ? s.DuzeltilmisPuan : null,
                s.Girdi ? soruBazli.GetValueOrDefault(s.Ogrenci.OgrenciNo) : null))
            .OrderBy(o => o.OgrenciNo, StringComparer.Ordinal)
            .ToList();

        var ders = await dersler.GetirAsync(dersId, ct) ?? throw new BulunamadiHatasi("Ders bulunamadı.");
        var egitmenler = await kullanicilar.IdlerleGetirAsync(ders.Egitmenler.Select(e => e.KullaniciId).ToList(), ct);
        var esikler = ZorlukEsikleri.Varsayilan;

        return new SinavFormuVerisi(
            genel,
            ders.OgretimTuru,
            ders.Sinif,
            egitmenler.OrderBy(k => k.AdSoyad, StringComparer.Create(new System.Globalization.CultureInfo("tr-TR"), false))
                .Select(k => string.IsNullOrWhiteSpace(k.Unvan) ? k.AdSoyad : $"{k.Unvan} {k.AdSoyad}")
                .ToList(),
            sinav.AcikUclu ? 1 : sinav.KitapcikSayisi,
            ciktiEsigi,
            esikler,
            SinavFormuKurali.Hesapla(liste, soruPuanlari, sinav.MaksPuan, basarilar, esikler),
            liste,
            ciktilar,
            sinav.SiraliKalemler.Select(k => new FormEkKalemi(k.Ad, k.Tur, k.Agirlik)).ToList(),
            tablo.Count(s => s.Girdi && s.DuzeltilmisDuzeltmesi is not null));
    }

    public async Task<RaporDosyasi> ExcelAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        rapor.Olustur(await VeriAsync(dersId, tur, ct));
}
