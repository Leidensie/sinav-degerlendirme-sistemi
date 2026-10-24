using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.Domain.Puanlama;

/// <summary>
/// Ham puan = Σ (doğru cevaplanan sorunun puanı) (GEREKSINIMLER §7.4). Öğrencinin kitapçığının anahtarı verilir; çoklu doğruda
/// doğru şıklardan biri yeterlidir. Boş/geçersiz cevap (<see cref="CevapKurali.Bos"/>) puan almaz. Sonuç ondalıklıdır;
/// sınav puanına çevirmek için <see cref="PuanYuvarlama.TamSayiya"/> kullanılır.
/// </summary>
public static class PuanlamaKurali
{
    public static decimal HamPuan(string cevaplar, IReadOnlyList<AnahtarSorusu> sorular)
    {
        var toplam = 0m;
        for (var i = 0; i < sorular.Count && i < cevaplar.Length; i++)
        {
            var cevap = cevaplar[i];
            if (cevap != CevapKurali.Bos && sorular[i].DogruSiklar.Contains(cevap))
            {
                toplam += sorular[i].Puan;
            }
        }

        return toplam;
    }
}
