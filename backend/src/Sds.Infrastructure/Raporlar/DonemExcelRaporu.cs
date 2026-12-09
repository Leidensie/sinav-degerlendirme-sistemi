using System.Globalization;
using ClosedXML.Excel;
using Sds.Application.DonemDegerlendirme;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;
using Sds.Domain.Notlandirma;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// Dönem Excel'i (GEREKSINIMLER §9.4): Kurs Özeti, Öğrenci Puanları, Sınav İstatistikleri, Öğrenme Çıktıları.
/// Dönem raporundaki değerler aynen yazılır (formül yok); puanlar 100 üzerindendir.
/// </summary>
public class DonemExcelRaporu : IRaporOlusturucu<DonemExcelVerisi>
{
    private const string Yok = "-";
    private static readonly CultureInfo Tr = new("tr-TR");
    private static readonly SinavTuru[] Turler = [SinavTuru.Vize, SinavTuru.Final, SinavTuru.Butunleme];

    public RaporDosyasi Olustur(DonemExcelVerisi veri)
    {
        var r = veri.Rapor;
        using var kitap = new XLWorkbook();
        KursOzeti(kitap.AddWorksheet("Kurs Özeti"), r);
        OgrenciPuanlari(kitap.AddWorksheet("Öğrenci Puanları"), veri);
        SinavIstatistikleri(kitap.AddWorksheet("Sınav İstatistikleri"), r);
        Ciktilar(kitap.AddWorksheet("Öğrenme Çıktıları"), r);
        return RaporYardimcisi.Kaydet(kitap, $"{RaporYardimcisi.DosyaAdiParcasi(r.Ders.Kod)}_Donem_Degerlendirmesi.xlsx");
    }

    private static void KursOzeti(IXLWorksheet s, DonemDegerlendirmeDto r)
    {
        var y = r.Kurallar.Yonetmelik;
        var o = r.Ozet;
        s.Cell(1, 1).Value = $"{r.Ders.Kod} – {r.Ders.Ad}";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 13;
        s.Cell(2, 1).Value = "Dönem Değerlendirmesi";

        (string Ad, XLCellValue Deger)[] satirlar =
        [
            ("Ders kodu", r.Ders.Kod),
            ("Ders adı", r.Ders.Ad),
            ("Akademik yıl", r.Ders.AkademikYil),
            ("Dönem", r.Ders.Donem == Donem.Guz ? "Güz" : "Bahar"),
            ("Toplam sınav sayısı", r.Sinavlar.Count),
            ("Sınavlar", string.Join(", ", r.Sinavlar.Select(x =>
                RaporYardimcisi.TarihYaz(x.SinavTarihi) is { } t ? $"{DersSilmeKurali.SinavTuruAdi(x.Tur)} ({t})" : DersSilmeKurali.SinavTuruAdi(x.Tur)))),
            ("Kayıtlı öğrenci", o.Toplam),
            ("Sınavlara giren", o.Giren),
            ("Geçti", o.Gecti),
            ("Şartlı", o.Sartli),
            ("Kaldı", o.Kaldi),
            ("Sınavlara girmedi", o.SinavlaraGirmedi),
            ("Başarı oranı (Geçti / Giren), %", Deger(o.BasariOrani)),
            ("Ağırlıklı ortalama (girenler)", Deger(o.Agirlikli.Ortalama)),
            ("Sınav ağırlıkları", $"Vize %{y.VizeAgirligi.ToString("0.##", Tr)} · Final / Bütünleme %{y.FinalAgirligi.ToString("0.##", Tr)}"),
            ("Geçme eşiği", y.GecmeEsigi),
            ("Şartlı harf(ler) · GANO eşiği", $"{string.Join(", ", y.SartliHarfler)} · {y.GanoEsigi.ToString("0.00", Tr)}"),
            ("Harf şeması", $"{y.HarfSemasi.Ad} (sürüm {y.HarfSemasi.Surum})"),
            ("Kuralların kopyalandığı tarih", r.KuralTarihi.ToOffset(TimeSpan.FromHours(3)).ToString("dd.MM.yyyy HH:mm", Tr)),
        ];
        var satir = 3;
        foreach (var (ad, deger) in satirlar)
        {
            satir++;
            s.Cell(satir, 1).Value = ad;
            s.Cell(satir, 1).Style.Font.Bold = true;
            s.Cell(satir, 2).Value = deger;
            s.Cell(satir, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }

        satir += 2;
        s.Cell(satir, 1).Value = "Harf notu";
        s.Cell(satir, 2).Value = "Alt sınır";
        s.Cell(satir, 3).Value = "Öğrenci sayısı";
        RaporYardimcisi.BaslikSatiri(s.Row(satir), 3);
        foreach (var h in r.HarfDagilimi)
        {
            satir++;
            s.Cell(satir, 1).Value = h.Harf;
            s.Cell(satir, 2).Value = y.HarfSemasi.Araliklar.FirstOrDefault(a => a.Harf == h.Harf)?.AltSinir ?? 0;
            s.Cell(satir, 3).Value = h.Sayi;
        }

        if (r.Uyarilar.Count > 0)
        {
            satir += 2;
            s.Cell(satir, 1).Value = "Uyarılar";
            s.Cell(satir, 1).Style.Font.Bold = true;
            foreach (var u in r.Uyarilar)
            {
                satir++;
                s.Cell(satir, 1).Value = u;
            }
        }

        s.Column(1).Width = 34;
        s.Column(2).Width = 48;
        s.Column(3).Width = 16;
    }

    private static void OgrenciPuanlari(IXLWorksheet s, DonemExcelVerisi v)
    {
        var r = v.Rapor;
        var turler = Turler.Where(t => r.Sinavlar.Any(x => x.Tur == t)).ToList();
        var basliklar = new List<string> { "Öğrenci No", "Ad Soyad" };
        foreach (var t in turler)
        {
            var ad = DersSilmeKurali.SinavTuruAdi(t);
            basliklar.Add(ad);
            basliklar.Add($"{ad} Harf");
        }

        basliklar.AddRange(["Etkin Sınav", "Ağırlıklı Ort.", "Harf", "Durum", "GANO", "Not"]);
        for (var i = 0; i < basliklar.Count; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Count);
        var satir = 1;
        foreach (var o in r.Ogrenciler)
        {
            satir++;
            var c = 1;
            RaporYardimcisi.MetinYaz(s.Cell(satir, c++), o.OgrenciNo);
            s.Cell(satir, c++).Value = o.AdSoyad;
            var harfler = v.SinavHarfleri.GetValueOrDefault(o.OgrenciNo);
            foreach (var t in turler)
            {
                var puan = t switch { SinavTuru.Vize => o.Vize, SinavTuru.Final => o.Final, _ => o.Butunleme };
                s.Cell(satir, c++).Value = puan is { } p ? p : Yok;
                s.Cell(satir, c++).Value = harfler?.GetValueOrDefault(t) ?? Yok;
            }

            s.Cell(satir, c++).Value = o.Etkin is { } e ? $"{e.ToString("0.##", Tr)} ({EtkinAdi(o.EtkinSinav)})" : Yok;
            s.Cell(satir, c++).Value = o.Agirlikli;
            s.Cell(satir, c++).Value = o.Harf;
            s.Cell(satir, c++).Value = DurumAdi(o);
            s.Cell(satir, c++).Value = o.Gano is { } g ? g : Yok;
            if (o.Gano is not null)
            {
                s.Cell(satir, c - 1).Style.NumberFormat.Format = "0.00";
            }

            var notlar = new List<string>();
            if (o.SinavlaraGirmedi)
            {
                notlar.Add("Sınavlara girmedi");
            }

            notlar.AddRange(o.EksikListeler.Select(t => $"{DersSilmeKurali.SinavTuruAdi(t)} listesinde yok"));
            s.Cell(satir, c).Value = string.Join("; ", notlar);
        }

        s.Columns().AdjustToContents();
        s.Column(2).Width = Math.Min(s.Column(2).Width, 40);
        s.SheetView.FreezeRows(1);
        s.Range(1, 1, Math.Max(satir, 1), basliklar.Count).SetAutoFilter();
    }

    private static void SinavIstatistikleri(IXLWorksheet s, DonemDegerlendirmeDto r)
    {
        string[] basliklar = ["Sınav", "Format", "Maks. Puan", "Toplam", "Giren", "Ortalama", "Medyan", "Std. Sapma", "En Yüksek", "En Düşük", "Başarı Oranı %", "Sınav Tarihi"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Length);
        var satir = 1;
        foreach (var x in r.Sinavlar)
        {
            satir++;
            s.Cell(satir, 1).Value = DersSilmeKurali.SinavTuruAdi(x.Tur);
            s.Cell(satir, 2).Value = x.Format == SinavFormati.AcikUclu ? "Açık uçlu" : "Çoktan seçmeli";
            s.Cell(satir, 3).Value = x.MaksPuan;
            Istatistik(s, satir, x.Ozet);
            s.Cell(satir, 11).Value = Deger(x.BasariOrani);
            s.Cell(satir, 12).Value = RaporYardimcisi.TarihYaz(x.SinavTarihi) ?? Yok;
        }

        satir++;
        s.Cell(satir, 1).Value = "Dönem (ağırlıklı ortalama)";
        s.Cell(satir, 2).Value = Yok;
        s.Cell(satir, 3).Value = 100;
        Istatistik(s, satir, r.Ozet.Agirlikli);
        s.Cell(satir, 11).Value = Deger(r.Ozet.BasariOrani);
        s.Cell(satir, 12).Value = Yok;
        s.Row(satir).Style.Font.Bold = true;

        satir += 2;
        s.Cell(satir, 1).Value = "Sınavların başarı oranı kendi geçme eşiğine göre (puanı eşiğin üzerinde olan / giren); dönem başarı oranı Geçti / Giren (şartlılar hariç).";
        s.Cell(satir, 1).Style.Font.Italic = true;
        s.Columns(1, basliklar.Length).AdjustToContents(1, satir - 2);
    }

    private static void Istatistik(IXLWorksheet s, int satir, Domain.Puanlama.OzetIstatistik o)
    {
        s.Cell(satir, 4).Value = o.Toplam;
        s.Cell(satir, 5).Value = o.Giren;
        s.Cell(satir, 6).Value = Deger(o.Ortalama);
        s.Cell(satir, 7).Value = Deger(o.Medyan);
        s.Cell(satir, 8).Value = Deger(o.StdSapma);
        s.Cell(satir, 9).Value = Deger(o.EnYuksek);
        s.Cell(satir, 10).Value = Deger(o.EnDusuk);
    }

    private static void Ciktilar(IXLWorksheet s, DonemDegerlendirmeDto r)
    {
        string[] basliklar = ["Sınav Türü", "Çıktı", "Açıklama", "Başarı Oranı %", $"Ulaşan Öğrenci % (≥ %{r.Kurallar.CiktiEsigi.ToString("0.##", Tr)})", "Öğrenci Sayısı"];
        for (var i = 0; i < basliklar.Length; i++)
        {
            s.Cell(1, i + 1).Value = basliklar[i];
        }

        RaporYardimcisi.BaslikSatiri(s.Row(1), basliklar.Length);
        var satir = 1;
        if (r.Ciktilar.Count == 0)
        {
            s.Cell(2, 1).Value = "Sınavlarda öğrenme çıktısı tanımlanmadı.";
            s.Column(1).Width = 40;
            return;
        }

        foreach (var t in Turler)
        {
            foreach (var c in r.Ciktilar)
            {
                if (c.Sinavlar.FirstOrDefault(x => x.Tur == t) is not { } x)
                {
                    continue;
                }

                satir++;
                s.Cell(satir, 1).Value = DersSilmeKurali.SinavTuruAdi(t);
                s.Cell(satir, 2).Value = c.Kod;
                s.Cell(satir, 3).Value = c.Aciklama;
                s.Cell(satir, 4).Value = x.Ortalama is null ? "Hesaplanamadı" : Deger(x.Ortalama);
                s.Cell(satir, 5).Value = Deger(x.UlasanOrani);
                s.Cell(satir, 6).Value = x.OgrenciSayisi;
            }
        }

        foreach (var c in r.Ciktilar)
        {
            satir++;
            s.Cell(satir, 1).Value = "Dönem (ağırlıklı)";
            s.Cell(satir, 2).Value = c.Kod;
            s.Cell(satir, 3).Value = c.Aciklama;
            s.Cell(satir, 4).Value = c.Ortalama is null ? "Hesaplanamadı" : Deger(c.Ortalama);
            s.Cell(satir, 5).Value = Deger(c.UlasanOrani);
            s.Cell(satir, 6).Value = c.OgrenciSayisi;
            s.Row(satir).Style.Font.Bold = true;
        }

        satir += 2;
        s.Cell(satir, 1).Value =
            "Dönem başarısı: her öğrencide vize ve etkin sınavdaki (final ya da bütünleme) çıktı başarısı sınav ağırlıklarıyla birleştirilir; " +
            "çıktının olmadığı ya da hesaplanamadığı sınavın ağırlığı diğerine geçer.";
        s.Cell(satir, 1).Style.Font.Italic = true;
        s.Columns(1, basliklar.Length).AdjustToContents(1, satir - 2);
        s.Column(3).Width = Math.Min(s.Column(3).Width, 70);
        s.Column(3).Style.Alignment.WrapText = true;
        s.SheetView.FreezeRows(1);
    }

    private static string EtkinAdi(EtkinSinav e) => e == EtkinSinav.Butunleme ? "Büt" : "Final";

    private static string DurumAdi(DonemOgrencisiDto o) => o.Durum switch
    {
        DonemDurumu.Gecti => o.GanoIleKarar ? "Geçti (GANO)" : "Geçti",
        DonemDurumu.Sartli => "Şartlı",
        _ => o.GanoIleKarar ? "Kaldı (GANO)" : "Kaldı",
    };

    private static XLCellValue Deger(decimal? d) => d is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : Yok;
}
