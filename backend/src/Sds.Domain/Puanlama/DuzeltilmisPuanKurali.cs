using Sds.Domain.Sinavlar;

namespace Sds.Domain.Puanlama;

/// <param name="Agirlik">Ağırlıklı notta yüzde (30 = %30); ek puanda boş.</param>
/// <param name="Deger">Öğrencinin değeri; girilmemişse 0 sayılır.</param>
public record KalemDegeri(EkNotTuru Tur, decimal? Agirlik, decimal? Deger);

/// <summary>
/// Düzeltilmiş puan (GEREKSINIMLER §7.4): önce ağırlıklı kalemler uygulanır
/// (sınav puanı × (100 − Σ ağırlık)% + Σ (kalem notu × ağırlık%)), sonra ek puanlar eklenir; sonuç [0, Maks] aralığına kırpılır
/// ve <see cref="PuanYuvarlama.TamSayiya"/> ile yuvarlanır. Sınav puanı, tabloda görünen (yuvarlanmış ya da elle girilmiş) ham puandır.
/// Elle düzeltilmiş puan bunun yerine geçer ve burada hesaba girmez.
/// </summary>
public static class DuzeltilmisPuanKurali
{
    public static decimal Hesapla(decimal sinavPuani, IReadOnlyCollection<KalemDegeri> kalemler, decimal maksPuan)
    {
        var agirliklar = kalemler.Where(k => k.Tur == EkNotTuru.AgirlikliNot).ToList();
        var toplamAgirlik = agirliklar.Sum(k => k.Agirlik ?? 0);
        EkNotKurali.AgirlikToplaminiDenetle(toplamAgirlik);

        var puan = sinavPuani * (100 - toplamAgirlik) / 100
            + agirliklar.Sum(k => (k.Deger ?? 0) * (k.Agirlik ?? 0) / 100)
            + kalemler.Where(k => k.Tur == EkNotTuru.EkPuan).Sum(k => k.Deger ?? 0);

        return PuanYuvarlama.TamSayiya(Math.Clamp(puan, 0, maksPuan));
    }
}
