using Sds.Application.Ortak;
using Sds.Domain;
using Sds.Domain.Dersler;
using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Sinavlar;

/// <summary>
/// Sihirbazın 2. adımı (GEREKSINIMLER §7.2). Arayüz her değişiklikte taslağı kaydeder (<see cref="KaydetAsync"/>, eksik olabilir);
/// "İleri" <see cref="TamamlaAsync"/>'dir.
/// </summary>
public class CevapAnahtariServisi(ISinavDeposu sinavlar, IBirimIs birimIs, TimeProvider saat)
{
    public async Task<CevapAnahtariDto> GetirAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        Dto(await sinavlar.GetirVeyaHataAsync(dersId, tur, ct));

    /// <summary>"Optikten seç" listesi: optik dosyasındaki tüm satırlar (cevap anahtarı satırı da).</summary>
    public async Task<IReadOnlyList<OptikSatiriDto>> OptikSatirlariAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        return sinav.OptikKayitlari.OrderBy(k => k.SatirNo)
            .Select(k => new OptikSatiriDto(k.SatirNo, k.OgrenciNo, k.AdSoyad, k.Kitapcik, k.Cevaplar, k.AnahtarSatiri))
            .ToList();
    }

    public Task<CevapAnahtariDto> KaydetAsync(Guid dersId, SinavTuru tur, CevapAnahtariIstegi istek, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.CevapAnahtariniKaydet(Girdi(istek), z), ct);

    public Task<CevapAnahtariDto> TamamlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.CevapAnahtariniTamamla(z), ct);

    public Task<CevapAnahtariDto> SifirlaAsync(Guid dersId, SinavTuru tur, CancellationToken ct = default) =>
        DegistirAsync(dersId, tur, (s, z) => s.CevapAnahtariniSifirla(z), ct);

    private async Task<CevapAnahtariDto> DegistirAsync(Guid dersId, SinavTuru tur, Action<Sinav, DateTimeOffset> islem, CancellationToken ct)
    {
        var sinav = await sinavlar.GetirVeyaHataAsync(dersId, tur, ct);
        islem(sinav, saat.GetUtcNow());
        await birimIs.KaydetAsync(ct);
        return Dto(sinav);
    }

    private static CevapAnahtariGirdisi Girdi(CevapAnahtariIstegi i)
    {
        if (i.Kitapciklar is null)
        {
            throw new IsKuraliHatasi("Kitapçık anahtarları eksik.");
        }

        return new CevapAnahtariGirdisi(
            i.MaksPuan,
            i.SoruSayisi,
            i.KitapcikSayisi,
            i.DinamikPuan,
            i.CokluDogru,
            i.Kitapciklar.Select(k => new KitapcikGirdisi(k.Kitapcik, k.KaynakSatirNo, k.Cevaplar ?? [], k.Puanlar ?? [])).ToList());
    }

    /// <summary>Optikte görülen en büyük kitapçık harfi (A–D); kitapçık sayısının başlangıç değeri.</summary>
    private static int OnerilenKitapcikSayisi(Sinav s)
    {
        var harfler = Kitapciklar.Harfler(Kitapciklar.EnFazla).ToList();
        return s.OptikKayitlari.Select(k => harfler.IndexOf(k.Kitapcik ?? string.Empty) + 1).Append(1).Max();
    }

    private static CevapAnahtariDto Dto(Sinav s)
    {
        var kayitli = s.CevapAnahtari;
        var onerilenKitapcik = OnerilenKitapcikSayisi(s);
        var anahtar = kayitli ?? Baslangic(s, onerilenKitapcik);
        var hatalar = kayitli is null ? ["Cevap anahtarı girilmedi."] : CevapAnahtariKurali.TamamlanmaHatalari(kayitli);

        return new CevapAnahtariDto(
            SinavEslemesi.Dto(s),
            anahtar.MaksPuan,
            anahtar.SoruSayisi,
            anahtar.KitapcikSayisi,
            anahtar.DinamikPuan,
            anahtar.CokluDogru,
            anahtar.Kitapciklar.Select(k => new KitapcikAnahtariDto(k.Kitapcik, k.KaynakSatirNo, k.Cevaplar, k.Puanlar)).ToList(),
            kayitli is not null,
            s.AnahtarTamam,
            s.OnerilenSoruSayisi,
            onerilenKitapcik,
            s.AnahtarUyarilari(),
            hatalar);
    }

    /// <summary>
    /// Hiç kaydedilmemiş anahtar için arayüzün başlangıç değerleri: soru sayısı optikten, puanlar dinamik. Optikte bir kitapçığın
    /// anahtar satırı (<c>000000000</c>) varsa o kitapçık "optikten seç" ile bu satır seçili gelir; hoca değiştirebilir.
    /// </summary>
    private static CevapAnahtariGirdisi Baslangic(Sinav s, int kitapcikSayisi)
    {
        var soru = Math.Clamp(s.OnerilenSoruSayisi ?? 1, 1, CevapAnahtariKurali.SoruSayisiEnFazla);
        var maks = CevapAnahtariKurali.VarsayilanMaksPuan;
        var puanlar = CevapAnahtariKurali.DinamikPuanlar(maks, soru);
        return new CevapAnahtariGirdisi(
            maks,
            soru,
            kitapcikSayisi,
            DinamikPuan: true,
            CokluDogru: false,
            Kitapciklar.Harfler(kitapcikSayisi)
                .Select(h => OnerilenAnahtarSatiri(s, h, kitapcikSayisi) is { } satir
                    ? new KitapcikGirdisi(h, satir.SatirNo, OptiktenCevaplar(satir.Cevaplar, soru), puanlar)
                    : new KitapcikGirdisi(h, null, Enumerable.Repeat(string.Empty, soru).ToList(), puanlar))
                .ToList());
    }

    /// <summary>
    /// Kitapçığın anahtar satırı: kitapçık alanı o harf olan ilk anahtar numaralı satır. Tek kitapçıkta kitapçık alanı boş
    /// tek anahtar satırı da kabul edilir.
    /// </summary>
    private static SinavOptikKaydi? OnerilenAnahtarSatiri(Sinav s, string harf, int kitapcikSayisi)
    {
        var anahtarlar = s.OptikKayitlari.Where(k => k.AnahtarSatiri).OrderBy(k => k.SatirNo).ToList();
        return anahtarlar.FirstOrDefault(k => k.Kitapcik == harf)
            ?? (kitapcikSayisi == 1 && anahtarlar.Count == 1 && anahtarlar[0].Kitapcik is null ? anahtarlar[0] : null);
    }

    /// <summary>Optik cevap dizisini anahtar biçimine çevirir: şık harfi ya da boş (arayüzdeki "optikten seç" ile aynı).</summary>
    private static List<string> OptiktenCevaplar(string cevaplar, int soru) =>
        Enumerable.Range(0, soru)
            .Select(i => i < cevaplar.Length && cevaplar[i] != CevapKurali.Bos ? cevaplar[i].ToString() : string.Empty)
            .ToList();
}
