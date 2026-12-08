using Sds.Domain.Puanlama;
using Sds.Domain.Sinavlar;

namespace Sds.Domain.Notlandirma;

public record HarfSayisi(string Harf, int Sayi);

/// <summary>Harf notu hesapları (GEREKSINIMLER §10). Sınav bazında da aynı şema düzeltilmiş puana uygulanır.</summary>
public static class HarfNotuKurali
{
    /// <summary>Puanı 100 üzerinden tam sayıya çevirir (maks. puan 100 değilse ölçeklenir, <see cref="PuanYuvarlama"/>).</summary>
    public static decimal YuzlukPuan(decimal puan, decimal maksPuan) =>
        maksPuan == 100 || maksPuan <= 0 ? puan : PuanYuvarlama.TamSayiya(puan / maksPuan * 100);

    /// <summary>Puanın harfi: alt sınırı puandan büyük olmayan ilk (en yüksek) harf.</summary>
    public static string Harf(HarfNotuSemasi sema, decimal puan, decimal maksPuan = 100)
    {
        var yuzluk = YuzlukPuan(puan, maksPuan);
        return (sema.Araliklar.FirstOrDefault(a => yuzluk >= a.AltSinir) ?? sema.Araliklar[^1]).Harf;
    }

    /// <summary>Şemadaki her harf için öğrenci sayısı, şema sırasıyla (sayısı 0 olan harfler dahil).</summary>
    public static IReadOnlyList<HarfSayisi> Dagilim(HarfNotuSemasi sema, IEnumerable<string> harfler)
    {
        var sayilar = harfler.GroupBy(h => h).ToDictionary(g => g.Key, g => g.Count());
        return sema.Harfler().Select(h => new HarfSayisi(h, sayilar.GetValueOrDefault(h))).ToList();
    }
}

public enum DonemDurumu
{
    Gecti,
    Sartli,
    Kaldi,
}

/// <summary>Ağırlıklı ortalamada finalin yerine sayılan sınav.</summary>
public enum EtkinSinav
{
    /// <summary>Ne finale ne bütünlemeye girdi (0 sayılır).</summary>
    Yok,
    Final,
    Butunleme,
}

/// <summary>Öğrencinin 100 üzerinden sınav puanları; boş = sınava girmedi (ya da sınav yok).</summary>
public record DonemPuanlari(decimal? Vize, decimal? Final, decimal? Butunleme);

/// <param name="Etkin">Etkin sınav puanı; ikisine de girmediyse boş (ağırlıklıda 0).</param>
/// <param name="Agirlikli">Tam sayıya yuvarlanmış ağırlıklı ortalama; harf buna göre verilir.</param>
/// <param name="SinavlaraGirmedi">Hiçbir sınava girmedi (düşük notla kalandan ayrı gösterilir, "Giren" sayılmaz).</param>
/// <param name="GanoIleKarar">Şartlı harf aldı ve durumu girilen GANO'ya göre belirlendi.</param>
public record DonemNotu(
    decimal? Etkin, EtkinSinav EtkinSinav, decimal Agirlikli, string Harf, DonemDurumu Durum, bool SinavlaraGirmedi, bool GanoIleKarar);

/// <param name="Giren">En az bir sınava giren öğrenci sayısı.</param>
/// <param name="Kaldi">Sınavlara girip kalanlar (hiçbir sınava girmeyenler <see cref="SinavlaraGirmedi"/>'de).</param>
/// <param name="BasariOrani">Geçti / Giren × 100 (şartlılar başarılı sayılmaz); kimse girmediyse boş.</param>
/// <param name="Agirlikli">Girenlerin ağırlıklı ortalamalarının istatistiği.</param>
public record DonemOzeti(int Toplam, int Giren, int Gecti, int Sartli, int Kaldi, int SinavlaraGirmedi, decimal? BasariOrani, OzetIstatistik Agirlikli);

/// <summary>
/// Dönem notu kuralları (GEREKSINIMLER §10), saf fonksiyonlar:
/// <list type="bullet">
/// <item>Etkin sınav = final ile bütünlemeden yüksek olanı (bütünlemeye girdiyse); eşitse final.</item>
/// <item>Ağırlıklı ortalama = vize × Vize% + etkin × Final%; girilmeyen sınav 0 sayılır; sonuç tam sayıya yuvarlanır.</item>
/// <item>Harf yuvarlanmış ortalamaya göre. Şartlı harfte (DC) GANO yoksa "Şartlı", GANO ≥ eşik ise Geçti, değilse Kaldı;
/// diğer harflerde ortalama ≥ geçme eşiği ise Geçti, değilse Kaldı.</item>
/// </list>
/// </summary>
public static class DonemNotuKurali
{
    public static (decimal? Puan, EtkinSinav Kaynak) Etkin(decimal? final, decimal? butunleme) =>
        butunleme is { } b && (final is null || b > final)
            ? (b, EtkinSinav.Butunleme)
            : final is { } f ? (f, EtkinSinav.Final) : (null, EtkinSinav.Yok);

    public static decimal AgirlikliOrtalama(NotlandirmaYonetmeligi y, decimal? vize, decimal? etkin) =>
        PuanYuvarlama.TamSayiya(((vize ?? 0) * y.VizeAgirligi + (etkin ?? 0) * y.FinalAgirligi) / 100);

    public static DonemDurumu Durum(NotlandirmaYonetmeligi y, decimal agirlikli, string harf, decimal? gano)
    {
        if (y.SartliHarfler.Contains(harf))
        {
            return gano is null ? DonemDurumu.Sartli : gano >= y.GanoEsigi ? DonemDurumu.Gecti : DonemDurumu.Kaldi;
        }

        return agirlikli >= y.GecmeEsigi ? DonemDurumu.Gecti : DonemDurumu.Kaldi;
    }

    public static DonemNotu Hesapla(NotlandirmaYonetmeligi y, DonemPuanlari p, decimal? gano)
    {
        var (etkin, kaynak) = Etkin(p.Final, p.Butunleme);
        var agirlikli = AgirlikliOrtalama(y, p.Vize, etkin);
        var harf = HarfNotuKurali.Harf(y.HarfSemasi, agirlikli);
        var sartli = y.SartliHarfler.Contains(harf);
        return new DonemNotu(
            etkin,
            kaynak,
            agirlikli,
            harf,
            Durum(y, agirlikli, harf, gano),
            p.Vize is null && p.Final is null && p.Butunleme is null,
            sartli && gano is not null);
    }

    public static DonemOzeti Ozet(IReadOnlyCollection<DonemNotu> notlar)
    {
        var girenler = notlar.Where(n => !n.SinavlaraGirmedi).ToList();
        var gecti = girenler.Count(n => n.Durum == DonemDurumu.Gecti);
        return new DonemOzeti(
            notlar.Count,
            girenler.Count,
            gecti,
            girenler.Count(n => n.Durum == DonemDurumu.Sartli),
            girenler.Count(n => n.Durum == DonemDurumu.Kaldi),
            notlar.Count - girenler.Count,
            girenler.Count == 0 ? null : (decimal)gecti / girenler.Count * 100,
            OzetIstatistik.Hesapla(notlar.Count, girenler.Select(n => n.Agirlikli).ToList()));
    }

    /// <summary>
    /// Öğrencinin dönem çıktı başarısı (GEREKSINIMLER §7.6 dönem düzeyi): vize ve etkin sınavdaki öğrenci çıktı başarılarının
    /// sınav ağırlıklarıyla ortalaması. Çıktının bulunmadığı ya da hesaplanamadığı sınav katılmaz (ağırlıklar yeniden dağıtılır);
    /// ikisi de yoksa boş.
    /// </summary>
    public static decimal? CiktiBasarisi(NotlandirmaYonetmeligi y, decimal? vize, decimal? etkin)
    {
        decimal toplam = 0, agirlik = 0;
        if (vize is { } v && y.VizeAgirligi > 0)
        {
            toplam += v * y.VizeAgirligi;
            agirlik += y.VizeAgirligi;
        }

        if (etkin is { } e && y.FinalAgirligi > 0)
        {
            toplam += e * y.FinalAgirligi;
            agirlik += y.FinalAgirligi;
        }

        return agirlik > 0 ? toplam / agirlik : null;
    }
}
