using System.Globalization;
using ClosedXML.Excel;
using Sds.Application.Raporlama;
using Sds.Domain.Dersler;
using Sds.Domain.Puanlama;
using Sds.Domain.Raporlama;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.Raporlar;

/// <summary>
/// "TF-BM-SBA-01 – Sınav Başarısı Analiz ve Değerlendirme Formu" (GEREKSINIMLER §9.3): Analiz, Liste, İOK Kağıt sayfaları.
/// Gerçek şablon gelene kadar yerleşim gereksinimdeki tarife göredir; şablon gelince yalnız bu sınıf değişir.
/// Tüm değerler hesaplanmış olarak yazılır, formül kullanılmaz (İyi/Orta/Kötü başlıklarındaki "#DEĞER!" hatası oluşmaz).
/// Grafikler yerel Excel grafiğidir (<see cref="ExcelGrafikleri"/>) ve hücrelerdeki değerlere bağlıdır.
/// </summary>
public class SinavFormuRaporu : IRaporOlusturucu<SinavFormuVerisi>
{
    public const string DokumanNo = "TF-BM-SBA-01";
    public const string FormAdi = "SINAV BAŞARISI ANALİZ VE DEĞERLENDİRME FORMU";
    public const string Universite = "T.C. SELÇUK ÜNİVERSİTESİ";
    public const string BolumAdi = "BİLGİSAYAR MÜHENDİSLİĞİ BÖLÜMÜ";
    private const string RevizyonTarihi = "-";
    private const string RevizyonNo = "00";

    public const string AnalizSayfasi = "Analiz";
    public const string ListeSayfasi = "Liste";
    public const string IokSayfasi = "İOK Kağıt";

    /// <summary>Analiz sayfasında soru sütunları bu genişlikte bloklara bölünür (25+ soruda yazdırılabilir kalsın).</summary>
    public const int SoruBlogu = 20;

    private const int SonSutun = SoruBlogu + 1;
    private const string Yok = "-";
    private static readonly CultureInfo Tr = new("tr-TR");
    private static readonly XLColor BolumRengi = XLColor.FromHtml("#FDE68A");
    private static readonly XLColor EtiketRengi = XLColor.FromHtml("#F3F4F6");

    public RaporDosyasi Olustur(SinavFormuVerisi veri)
    {
        var tur = DersSilmeKurali.SinavTuruAdi(veri.Genel.SinavTuru);
        int histogramBaslik, histogramSayi, grafikSatiri;
        using var kitap = new XLWorkbook();
        var analiz = kitap.AddWorksheet(AnalizSayfasi);
        var liste = kitap.AddWorksheet(ListeSayfasi);
        var iok = kitap.AddWorksheet(IokSayfasi);
        (histogramBaslik, histogramSayi, grafikSatiri) = Analiz(analiz, veri, tur);
        Liste(liste, veri, tur);
        Iok(iok, veri, tur);

        byte[] icerik;
        using (var akis = new MemoryStream())
        {
            kitap.SaveAs(akis);
            icerik = akis.ToArray();
        }

        var n = veri.Hesap.Sorular.Count;
        var sonSoru = XLHelper.GetColumnLetterFromNumber(ListeIlkSoruSutunu + Math.Max(n, 1) - 1);
        var ilkSoru = XLHelper.GetColumnLetterFromNumber(ListeIlkSoruSutunu);
        var aralikSon = XLHelper.GetColumnLetterFromNumber(1 + SinavFormuKurali.AralikSinirlari.Count);
        icerik = ExcelGrafikleri.Ekle(icerik, AnalizSayfasi,
        [
            new SutunGrafigi(
                "Sorulara Göre Ortalama Puanlar",
                "Sınıf ortalaması",
                $"'{ListeSayfasi}'!${ilkSoru}${ListeBaslikSatiri}:${sonSoru}${ListeBaslikSatiri}",
                $"'{ListeSayfasi}'!${ilkSoru}${ListeOrtalamaSatiri}:${sonSoru}${ListeOrtalamaSatiri}",
                veri.Hesap.Sorular.Select(s => $"S{s.SoruNo}").ToList(),
                veri.Hesap.Sorular.Select(s => Yuvarla(s.SinifOrtalamasi)).ToList(),
                "Soru",
                "Ortalama puan",
                (0, grafikSatiri),
                (11, grafikSatiri + 18)),
            new SutunGrafigi(
                "Tüm Notlar için Histogram",
                "Öğrenci sayısı",
                $"'{AnalizSayfasi}'!$B${histogramBaslik}:${aralikSon}${histogramBaslik}",
                $"'{AnalizSayfasi}'!$B${histogramSayi}:${aralikSon}${histogramSayi}",
                veri.Hesap.Araliklar.Select(a => a.Etiket).ToList(),
                veri.Hesap.Araliklar.Select(a => (decimal?)a.Sayi).ToList(),
                "Puan aralığı",
                "Öğrenci sayısı",
                (11, grafikSatiri),
                (SonSutun, grafikSatiri + 18)),
        ]);

        return new RaporDosyasi(
            $"{RaporYardimcisi.DosyaAdiParcasi(veri.Genel.DersKodu)}_{RaporYardimcisi.DosyaAdiParcasi(tur)}_{DokumanNo}.xlsx",
            RaporDosyasi.ExcelTuru,
            icerik);
    }

    // ---- Analiz ----

    /// <returns>Histogram tablosunun başlık ve sayı satırları, grafiklerin başladığı satır (0 tabanlı).</returns>
    private static (int HistogramBaslik, int HistogramSayi, int GrafikSatiri) Analiz(IXLWorksheet s, SinavFormuVerisi v, string tur)
    {
        var g = v.Genel;
        var h = v.Hesap;
        s.Style.Font.FontName = "Calibri";
        s.Style.Font.FontSize = 10;
        s.Column(1).Width = 30;
        for (var c = 2; c <= SonSutun; c++)
        {
            s.Column(c).Width = 6.2;
        }

        // Başlık bloğu: solda kurum/ders/form, sağda doküman bilgileri.
        var dersBasligi = v.OgretimTuru is { } ot ? $"{g.DersAdi} ({OgretimTuruKisa(ot)})" : g.DersAdi;
        string[] solBaslik = [Universite, BolumAdi, dersBasligi, FormAdi];
        (string, string)[] sagBaslik = [("Doküman No", DokumanNo), ("Revizyon Tarihi", RevizyonTarihi), ("Revizyon No", RevizyonNo), ("Sayfa No", "1")];
        for (var i = 0; i < 4; i++)
        {
            var r = i + 1;
            var sol = s.Range(r, 1, r, 15).Merge();
            sol.Value = solBaslik[i];
            sol.Style.Font.Bold = true;
            sol.Style.Font.FontSize = i == 3 ? 11 : 12;
            sol.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            var etiket = s.Range(r, 16, r, 18).Merge();
            etiket.Value = sagBaslik[i].Item1;
            etiket.Style.Fill.BackgroundColor = EtiketRengi;
            var deger = s.Range(r, 19, r, SonSutun).Merge();
            deger.Value = sagBaslik[i].Item2;
            deger.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            s.Row(r).Height = 18;
        }

        Cerceve(s.Range(1, 1, 4, SonSutun));

        var satir = 6;
        Bolum(s, satir++, "DERS BİLGİLERİ");
        var dersBas = satir;
        IkiliAlan(s, satir++, "Dersin Adı", g.DersAdi, "Öğretim Türü", v.OgretimTuru is { } t ? OgretimTuruKisa(t) : Yok);
        IkiliAlan(s, satir++, "Dersin Kodu", g.DersKodu, "Öğretim Yılı", g.AkademikYil);
        IkiliAlan(s, satir++, "Sınıfı", v.Sinif is { } sinif ? sinif : Yok, "Dönemi", g.Donem == Donem.Guz ? "Güz" : "Bahar");
        IkiliAlan(s, satir++, "Öğretim Elemanı", v.OgretimElemanlari.Count == 0 ? Yok : string.Join(", ", v.OgretimElemanlari), "Öğrenci Sayısı", h.Toplam);
        Cerceve(s.Range(dersBas, 1, satir - 1, SonSutun));

        satir++;
        Bolum(s, satir++, "SINAV BİLGİLERİ");
        var sinavBas = satir;
        IkiliAlan(s, satir++, "Sınav Türü", tur, "Sınav Tarihi", RaporYardimcisi.TarihYaz(g.SinavTarihi) ?? string.Empty);
        IkiliAlan(s, satir++, "Sınav Formatı", g.Format == SinavFormati.AcikUclu ? "Açık Uçlu" : "Çoktan Seçmeli", "Maksimum Puan", g.MaksPuan);
        IkiliAlan(s, satir++, "Grup Sayısı", v.GrupSayisi, "Soru Sayısı", g.SoruSayisi);
        IkiliAlan(s, satir++, "Sınava Giren Öğrenci Sayısı", h.Giren, "Girmeyen Öğrenci Sayısı", h.Girmeyen);
        IkiliAlan(s, satir++, "Ortalama, düz. puan (0–15 dahil)", Deger(h.Ortalama), "Ortalama, düz. puan (0–15 hariç)", Deger(h.OrtalamaDusukHaric));
        IkiliAlan(s, satir++, "Standart Sapma, düz. puan", Deger(h.StdSapma), "Soru Analizine Katılan", h.SoruBazliOgrenciSayisi);
        Cerceve(s.Range(sinavBas, 1, satir - 1, SonSutun));

        // Puan aralıkları (histogram grafiğinin verisi; hücreler birleştirilmez ki grafik aralığı bitişik olsun).
        satir++;
        Bolum(s, satir++, g.MaksPuan == 100 ? "PUAN ARALIKLARINA GÖRE ÖĞRENCİ DAĞILIMI" : "PUAN ARALIKLARINA GÖRE ÖĞRENCİ DAĞILIMI (100 üzerinden)");
        var histogramBaslik = satir;
        Etiket(s.Cell(satir, 1), "Puan Aralığı");
        Etiket(s.Cell(satir + 1, 1), "Öğrenci Sayısı");
        Etiket(s.Cell(satir + 2, 1), "Yüzde (%)");
        for (var i = 0; i < h.Araliklar.Count; i++)
        {
            var a = h.Araliklar[i];
            var c = i + 2;
            Etiket(s.Cell(satir, c), a.Etiket);
            s.Cell(satir, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            s.Cell(satir + 1, c).Value = a.Sayi;
            s.Cell(satir + 2, c).Value = Deger(a.Yuzde);
            s.Cell(satir + 2, c).Style.NumberFormat.Format = "0.00";
        }

        var toplamSutunu = h.Araliklar.Count + 2;
        Etiket(s.Cell(satir, toplamSutunu), "Toplam");
        s.Cell(satir + 1, toplamSutunu).Value = h.Giren;
        s.Cell(satir + 2, toplamSutunu).Value = h.Giren == 0 ? Yok : 100;
        s.Range(satir, 2, satir + 2, toplamSutunu).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        Cerceve(s.Range(satir, 1, satir + 2, toplamSutunu));
        satir += 4;

        // Öğrenme çıktıları ve başarıları (GEREKSINIMLER §7.6: ortalama ve ulaşan oranı birlikte).
        Bolum(s, satir++, $"ÖĞRENME ÇIKTILARI (başarı: öğrenci çıktı başarılarının ortalaması · ulaşan: ≥ %{v.CiktiEsigi.ToString("0.##", Tr)})");
        var ciktiBas = satir;
        if (v.Ciktilar.Count == 0)
        {
            s.Range(satir, 1, satir, SonSutun).Merge().Value = "Bu sınavda öğrenme çıktısı tanımlanmadı.";
            satir++;
        }

        foreach (var c in v.Ciktilar)
        {
            Etiket(s.Cell(satir, 1), c.Kod);
            var aciklama = s.Range(satir, 2, satir, 15).Merge();
            aciklama.Value = c.Aciklama;
            aciklama.Style.Alignment.WrapText = true;
            aciklama.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
            var basari = s.Range(satir, 16, satir, SonSutun).Merge();
            basari.Value = c.Ortalama is null
                ? "Hesaplanamadı"
                : $"Başarı %{c.Ortalama.Value.ToString("0.0", Tr)} · Ulaşan %{(c.UlasanOrani ?? 0).ToString("0.0", Tr)}";
            basari.Style.Alignment.WrapText = true;
            s.Row(satir).Height = 14 * Math.Max(1, (int)Math.Ceiling(c.Aciklama.Length / 85.0));
            satir++;
        }

        Cerceve(s.Range(ciktiBas, 1, satir - 1, SonSutun));

        // Hocanın dolduracağı serbest metin kutusu.
        satir++;
        Bolum(s, satir++, "SINAVIN DEĞERLENDİRMESİ");
        var kutu = s.Range(satir, 1, satir + 5, SonSutun).Merge();
        if (!string.IsNullOrWhiteSpace(g.Degerlendirme))
        {
            kutu.Value = g.Degerlendirme;
            // Uzun metin kutuya sığsın: satır yüksekliği metnin kabaca satır sayısına göre.
            var satirSayisi = g.Degerlendirme.Split('\n').Sum(p => 1 + (p.Length / 140));
            for (var i = 0; i < 6; i++)
            {
                s.Row(satir + i).Height = Math.Max(15, satirSayisi * 13.5 / 6);
            }
        }

        kutu.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        kutu.Style.Alignment.WrapText = true;
        Cerceve(kutu);
        satir += 7;

        // Soru – çıktı matrisi, puan, sınıf ortalaması, zorluk; 20 soruluk bloklar.
        Bolum(s, satir++, "SORULARIN DERS ÖĞRENME ÇIKTILARI İLE İLİŞKİLENDİRİLMESİ");
        var ciktiSorulari = v.Ciktilar.Select(c => c.Sorular.ToHashSet()).ToList();
        for (var bas = 0; bas < h.Sorular.Count; bas += SoruBlogu)
        {
            var blok = h.Sorular.Skip(bas).Take(SoruBlogu).ToList();
            var blokBas = satir;
            Etiket(s.Cell(satir, 1), "Soru No");
            for (var i = 0; i < blok.Count; i++)
            {
                Etiket(s.Cell(satir, i + 2), blok[i].SoruNo);
            }

            satir++;
            for (var k = 0; k < v.Ciktilar.Count; k++)
            {
                Etiket(s.Cell(satir, 1), v.Ciktilar[k].Kod);
                for (var i = 0; i < blok.Count; i++)
                {
                    if (ciktiSorulari[k].Contains(blok[i].SoruNo))
                    {
                        s.Cell(satir, i + 2).Value = "x";
                    }
                }

                satir++;
            }

            Etiket(s.Cell(satir, 1), "Puan");
            Etiket(s.Cell(satir + 1, 1), "Sınıf Ortalaması");
            Etiket(s.Cell(satir + 2, 1), "Zorluk Derecesi");
            for (var i = 0; i < blok.Count; i++)
            {
                s.Cell(satir, i + 2).Value = Yuvarla(blok[i].Puan);
                s.Cell(satir + 1, i + 2).Value = Deger(blok[i].SinifOrtalamasi);
                s.Cell(satir + 1, i + 2).Style.NumberFormat.Format = "0.00";
                s.Cell(satir + 2, i + 2).Value = blok[i].Zorluk is { } z ? z : Yok;
            }

            satir += 3;
            var aralik = s.Range(blokBas, 1, satir - 1, blok.Count + 1);
            aralik.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            s.Range(blokBas, 1, satir - 1, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            Cerceve(aralik);
            satir++;
        }

        var e = v.ZorlukEsikleri;
        var olcut = g.Format == SinavFormati.AcikUclu ? "ortalama puanın tam puana oranına" : "doğru cevaplayan öğrenci oranına";
        Not(s, satir++, $"Zorluk derecesi sorunun {olcut} göre: 1 Çok Kolay (≥ %{e.CokKolay:0.##}) · 2 Kolay (%{e.Kolay:0.##}–{e.CokKolay - 1:0.##}) · " +
                        $"3 Orta (%{e.Orta:0.##}–{e.Kolay - 1:0.##}) · 4 Zor (%{e.Zor:0.##}–{e.Orta - 1:0.##}) · 5 Çok Zor (< %{e.Zor:0.##}).");
        if (h.SoruBazliOgrenciSayisi < h.Giren)
        {
            Not(s, satir++, h.SoruBazliOgrenciSayisi == 0
                ? "Soru bazlı puan olmadığı için soru ortalamaları ve zorluk dereceleri hesaplanamadı."
                : $"Soru ortalamaları soru bazlı puanı olan {h.SoruBazliOgrenciSayisi} öğrenciden hesaplandı " +
                  $"({h.Giren - h.SoruBazliOgrenciSayisi} öğrencinin yalnız toplam puanı var ya da puanı elle girildi).");
        }

        satir++;
        Bolum(s, satir++, "GRAFİKLER");
        var grafikSatiri = satir - 1;

        s.PageSetup.PaperSize = XLPaperSize.A4Paper;
        s.PageSetup.PageOrientation = XLPageOrientation.Portrait;
        s.PageSetup.FitToPages(1, 0);
        s.PageSetup.Margins.SetLeft(0.4).SetRight(0.4).SetTop(0.5).SetBottom(0.5);
        s.PageSetup.Footer.Center.AddText($"{DokumanNo} · Sayfa &P / &N");
        s.PageSetup.PrintAreas.Add(1, 1, grafikSatiri + 19, SonSutun);
        return (histogramBaslik, histogramBaslik + 1, grafikSatiri);
    }

    // ---- Liste ----

    /// <summary>Liste sayfasının başlığı altındaki açıklama: düzeltilmiş puana neyin katıldığı. Ek kalem ve elle düzeltme yoksa boş.</summary>
    internal static string? PuanAciklamasi(SinavFormuVerisi v)
    {
        var parcalar = new List<string>();
        if (v.EkKalemler.Count > 0)
        {
            var kalemler = v.EkKalemler.Select(k => k.Tur == EkNotTuru.AgirlikliNot && k.Agirlik is { } a
                ? $"{k.Ad} %{a.ToString("0.##", Tr)}"
                : $"{k.Ad} (ek puan)");
            parcalar.Add($"Düzeltilmiş puan ek not kalemlerini içerir: {string.Join(", ", kalemler)}.");
        }

        if (v.ElleDuzeltilenSayisi > 0)
        {
            parcalar.Add($"{v.ElleDuzeltilenSayisi} öğrencinin düzeltilmiş puanı elle girildi.");
        }

        return parcalar.Count == 0 ? null : string.Join(" ", parcalar) + " S1..Sn sütunları yalnız sınav kağıdını gösterir.";
    }

    private const int ListeBaslikSatiri = 3;
    private const int ListeOrtalamaSatiri = 4;
    private const int ListeHamSutunu = 4;
    private const int ListePuanSutunu = 5;
    private const int ListeIlkSoruSutunu = 6;

    private static void Liste(IXLWorksheet s, SinavFormuVerisi v, string tur)
    {
        var g = v.Genel;
        var h = v.Hesap;
        s.Style.Font.FontSize = 10;
        s.Cell(1, 1).Value = $"{g.DersKodu} – {g.DersAdi} · {tur} Sınavı · Öğrenci Listesi";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 12;

        // S1..Sn yalnız sınav kağıdıdır ve toplamı ham puandır; düzeltilmiş puan ek not kalemlerini (ve elle düzeltmeyi) de içerir.
        var not = PuanAciklamasi(v);
        if (not is not null)
        {
            s.Cell(2, 1).Value = not;
            s.Cell(2, 1).Style.Font.Italic = true;
        }

        string[] sabit = ["Sıra No", "Öğrenci No", "Ad Soyad", "Ham Puan", "Düzeltilmiş Puan"];
        for (var i = 0; i < sabit.Length; i++)
        {
            s.Cell(ListeBaslikSatiri, i + 1).Value = sabit[i];
        }

        for (var i = 0; i < h.Sorular.Count; i++)
        {
            s.Cell(ListeBaslikSatiri, ListeIlkSoruSutunu + i).Value = $"S{h.Sorular[i].SoruNo}";
        }

        var sonSutun = ListeIlkSoruSutunu + h.Sorular.Count - 1;
        RaporYardimcisi.BaslikSatiri(s.Row(ListeBaslikSatiri), Math.Max(sonSutun, ListePuanSutunu));

        // Üstte sorulara göre ortalama puanlar (grafiğin verisi) ve soruların tam puanı.
        var ort = s.Range(ListeOrtalamaSatiri, 1, ListeOrtalamaSatiri, 3).Merge();
        ort.Value = "Sorulara göre ort. puanlar";
        ort.Style.Font.Bold = true;
        s.Cell(ListeOrtalamaSatiri, ListeHamSutunu).Value = Deger(h.HamOrtalama);
        s.Cell(ListeOrtalamaSatiri, ListePuanSutunu).Value = Deger(h.Ortalama);
        var tam = s.Range(ListeOrtalamaSatiri + 1, 1, ListeOrtalamaSatiri + 1, 3).Merge();
        tam.Value = "Soru puanı (tam puan)";
        tam.Style.Font.Italic = true;
        s.Cell(ListeOrtalamaSatiri + 1, ListeHamSutunu).Value = g.MaksPuan;
        s.Cell(ListeOrtalamaSatiri + 1, ListePuanSutunu).Value = g.MaksPuan;
        for (var i = 0; i < h.Sorular.Count; i++)
        {
            s.Cell(ListeOrtalamaSatiri, ListeIlkSoruSutunu + i).Value = Deger(h.Sorular[i].SinifOrtalamasi);
            s.Cell(ListeOrtalamaSatiri + 1, ListeIlkSoruSutunu + i).Value = Yuvarla(h.Sorular[i].Puan);
        }

        s.Range(ListeOrtalamaSatiri, ListeHamSutunu, ListeOrtalamaSatiri, Math.Max(sonSutun, ListePuanSutunu)).Style.NumberFormat.Format = "0.00";
        s.Range(ListeOrtalamaSatiri, 1, ListeOrtalamaSatiri + 1, Math.Max(sonSutun, ListePuanSutunu)).Style.Fill.BackgroundColor = EtiketRengi;

        var r = ListeOrtalamaSatiri + 1;
        var sira = 0;
        foreach (var o in v.Liste)
        {
            r++;
            s.Cell(r, 1).Value = ++sira;
            RaporYardimcisi.MetinYaz(s.Cell(r, 2), o.OgrenciNo);
            s.Cell(r, 3).Value = o.AdSoyad;
            s.Cell(r, ListeHamSutunu).Value = o.Puan is null ? "Girmedi" : o.HamPuan is { } ham ? ham : Yok;
            s.Cell(r, ListePuanSutunu).Value = o.Puan is { } p ? p : "Girmedi";
            if (o.SoruPuanlari is { } puanlar)
            {
                for (var i = 0; i < puanlar.Count; i++)
                {
                    s.Cell(r, ListeIlkSoruSutunu + i).Value = Yuvarla(puanlar[i]);
                }
            }
        }

        if (h.SoruBazliOgrenciSayisi < h.Giren)
        {
            r += 2;
            s.Cell(r, 1).Value = "Soru puanı boş olan öğrencilerin yalnız toplam puanı var ya da puanı elle girildi; soru ortalamalarına katılmadı.";
            s.Cell(r, 1).Style.Font.Italic = true;
        }

        s.Columns(1, ListePuanSutunu).AdjustToContents(ListeBaslikSatiri, r);
        s.Column(3).Width = Math.Min(Math.Max(s.Column(3).Width, 24), 40);
        for (var c = ListeIlkSoruSutunu; c <= sonSutun; c++)
        {
            s.Column(c).Width = 6;
        }

        s.Range(ListeBaslikSatiri, ListeIlkSoruSutunu, r, Math.Max(sonSutun, ListeIlkSoruSutunu)).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        s.SheetView.Freeze(ListeOrtalamaSatiri + 1, 3);
        s.PageSetup.PaperSize = XLPaperSize.A4Paper;
        s.PageSetup.PageOrientation = h.Sorular.Count > 15 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait;
        s.PageSetup.FitToPages(1, 0);
        s.PageSetup.SetRowsToRepeatAtTop(ListeBaslikSatiri, ListeOrtalamaSatiri + 1);
        s.PageSetup.Footer.Center.AddText($"{DokumanNo} · Liste · Sayfa &P / &N");
    }

    // ---- İOK Kağıt ----

    /// <summary>
    /// İyi / Orta / Kötü kağıtlar (GEREKSINIMLER-v2 §6). Satırlar sorular; her kağıt bir sütun (açık uçlu: soru puanı) ya da dört sütun
    /// (çoktan seçmeli: cevap, doğru cevap, durum D/Y/B, soru puanı). Ayrı İOK Excel'i de bu sayfayı kullanır.
    /// </summary>
    internal static void Iok(IXLWorksheet s, SinavFormuVerisi v, string tur)
    {
        var g = v.Genel;
        var h = v.Hesap;
        s.Style.Font.FontSize = 10;
        s.Cell(1, 1).Value = $"{g.DersKodu} – {g.DersAdi} · {tur} Sınavı · İyi / Orta / Kötü Kağıt";
        s.Cell(1, 1).Style.Font.Bold = true;
        s.Cell(1, 1).Style.Font.FontSize = 12;
        var kac = h.KagitSayisi == 1 ? string.Empty : $"{h.KagitSayisi} ";
        s.Cell(2, 1).Value =
            $"İyi: en yüksek {kac}puan · Orta: sınıf ortalamasına ({(h.Ortalama is { } o ? o.ToString("0.00", Tr) : Yok)}) en yakın {kac}puan · " +
            $"Kötü: en düşük {kac}puan. Yalnız soru bazlı puanı olan öğrenciler arasından seçilir; eşitlikte küçük öğrenci numarası.";
        s.Cell(2, 1).Style.Font.Italic = true;

        if (h.IyiKagitlar.Count == 0 || h.OrtaKagitlar.Count == 0 || h.KotuKagitlar.Count == 0)
        {
            s.Cell(4, 1).Value = "Soru bazlı puan olmadığı için İyi / Orta / Kötü kağıt seçilemedi.";
            s.Column(1).Width = 30;
            return;
        }

        var kagitlar = new List<(string Baslik, FormKagidi Kagit)>();
        foreach (var (ad, grup) in new[] { ("İyi", h.IyiKagitlar), ("Orta", h.OrtaKagitlar), ("Kötü", h.KotuKagitlar) })
        {
            for (var i = 0; i < grup.Count; i++)
            {
                var sira = h.KagitSayisi == 1 ? string.Empty : $" {i + 1}";
                kagitlar.Add(($"{ad} Kağıt{sira} ({Puan(grup[i].Puan)} puan)", grup[i]));
            }
        }

        var cevapli = kagitlar.All(k => k.Kagit.Cevaplar is { } c && c.Count == h.Sorular.Count);
        var genislik = cevapli ? 4 : 1;
        var sonSutun = 3 + (kagitlar.Count * genislik);
        var r = 4;
        s.Cell(r, 1).Value = "Soru";
        s.Cell(r, 2).Value = "Soru Puanı";
        s.Cell(r, 3).Value = "Sınıf Ortalaması";
        for (var k = 0; k < kagitlar.Count; k++)
        {
            var ilkSutun = 4 + (k * genislik);
            s.Cell(r, ilkSutun).Value = kagitlar[k].Baslik;
            if (genislik > 1)
            {
                s.Range(r, ilkSutun, r, ilkSutun + genislik - 1).Merge();
            }
        }

        RaporYardimcisi.BaslikSatiri(s.Row(r), sonSutun);
        r++;
        Etiket(s.Cell(r, 1), "Öğrenci No");
        Etiket(s.Cell(r + 1, 1), "Ad Soyad");
        for (var k = 0; k < kagitlar.Count; k++)
        {
            var ilkSutun = 4 + (k * genislik);
            RaporYardimcisi.MetinYaz(s.Cell(r, ilkSutun), kagitlar[k].Kagit.OgrenciNo);
            s.Cell(r + 1, ilkSutun).Value = kagitlar[k].Kagit.AdSoyad;
            if (genislik > 1)
            {
                s.Range(r, ilkSutun, r, ilkSutun + genislik - 1).Merge();
                s.Range(r + 1, ilkSutun, r + 1, ilkSutun + genislik - 1).Merge();
            }
        }

        r += 2;
        if (cevapli)
        {
            for (var k = 0; k < kagitlar.Count; k++)
            {
                string[] alt = ["Cevap", "Doğru", "Durum", "Puan"];
                for (var a = 0; a < alt.Length; a++)
                {
                    Etiket(s.Cell(r, 4 + (k * genislik) + a), alt[a]);
                }
            }

            r++;
        }

        var ilk = r;
        foreach (var q in h.Sorular)
        {
            s.Cell(r, 1).Value = $"S{q.SoruNo}";
            s.Cell(r, 2).Value = Yuvarla(q.Puan);
            s.Cell(r, 3).Value = Deger(q.SinifOrtalamasi);
            for (var k = 0; k < kagitlar.Count; k++)
            {
                var kagit = kagitlar[k].Kagit;
                var sutun = 4 + (k * genislik);
                if (cevapli)
                {
                    var c = kagit.Cevaplar![q.SoruNo - 1];
                    s.Cell(r, sutun).Value = c.Durum == CevapDurumu.Bos ? Yok : c.Verilen;
                    s.Cell(r, sutun + 1).Value = c.Dogru;
                    s.Cell(r, sutun + 2).Value = CevapDurumuKisa(c.Durum);
                    sutun += 3;
                }

                s.Cell(r, sutun).Value = Yuvarla(kagit.SoruPuanlari[q.SoruNo - 1]);
            }

            r++;
        }

        Etiket(s.Cell(r, 1), "Soru puanları toplamı");
        s.Cell(r, 2).Value = Yuvarla(h.Sorular.Sum(q => q.Puan));
        s.Cell(r, 3).Value = Deger(h.Sorular.All(q => q.SinifOrtalamasi is not null) ? h.Sorular.Sum(q => q.SinifOrtalamasi) : null);
        for (var k = 0; k < kagitlar.Count; k++)
        {
            s.Cell(r, 4 + (k * genislik) + genislik - 1).Value = Yuvarla(kagitlar[k].Kagit.SoruPuanlari.Sum());
        }

        s.Row(r).Style.Font.Bold = true;
        s.Range(ilk, 3, r, 3).Style.NumberFormat.Format = "0.00";
        s.Range(4, 2, r, sonSutun).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        Cerceve(s.Range(4, 1, r, sonSutun));
        if (cevapli)
        {
            s.Cell(r + 2, 1).Value = "Durum: D = doğru, Y = yanlış, B = boş. Doğru: öğrencinin kendi kitapçığındaki doğru şık(lar).";
            s.Cell(r + 2, 1).Style.Font.Italic = true;
        }

        s.Columns(1, sonSutun).AdjustToContents();
        s.Column(1).Width = Math.Max(s.Column(1).Width, 22);
        s.PageSetup.PaperSize = XLPaperSize.A4Paper;
        s.PageSetup.PageOrientation = sonSutun > 8 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait;
        s.PageSetup.FitToPages(1, 0);
        s.PageSetup.Footer.Center.AddText($"{DokumanNo} · İOK Kağıt · Sayfa &P / &N");
    }

    public static string CevapDurumuKisa(CevapDurumu d) => d switch
    {
        CevapDurumu.Dogru => "D",
        CevapDurumu.Yanlis => "Y",
        _ => "B",
    };

    // ---- Yardımcılar ----

    private static void Bolum(IXLWorksheet s, int satir, string baslik)
    {
        var r = s.Range(satir, 1, satir, SonSutun).Merge();
        r.Value = baslik;
        r.Style.Font.Bold = true;
        r.Style.Fill.BackgroundColor = BolumRengi;
        Cerceve(r);
    }

    private static void IkiliAlan(IXLWorksheet s, int satir, string sol, XLCellValue solDeger, string sag, XLCellValue sagDeger)
    {
        Etiket(s.Cell(satir, 1), sol);
        var d1 = s.Range(satir, 2, satir, 10).Merge();
        d1.Value = solDeger;
        d1.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        d1.Style.Alignment.WrapText = true;
        var e2 = s.Range(satir, 11, satir, 15).Merge();
        e2.Value = sag;
        e2.Style.Font.Bold = true;
        e2.Style.Fill.BackgroundColor = EtiketRengi;
        var d2 = s.Range(satir, 16, satir, SonSutun).Merge();
        d2.Value = sagDeger;
        d2.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
    }

    private static void Etiket(IXLCell hucre, XLCellValue deger)
    {
        hucre.Value = deger;
        hucre.Style.Font.Bold = true;
        hucre.Style.Fill.BackgroundColor = EtiketRengi;
    }

    private static void Not(IXLWorksheet s, int satir, string metin)
    {
        var r = s.Range(satir, 1, satir, SonSutun).Merge();
        r.Value = metin;
        r.Style.Font.Italic = true;
        r.Style.Font.FontSize = 9;
        r.Style.Alignment.WrapText = true;
        s.Row(satir).Height = 24;
    }

    private static void Cerceve(IXLRange r)
    {
        r.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        r.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
    }

    private static string OgretimTuruKisa(OgretimTuru t) => t switch
    {
        OgretimTuru.NormalOgretim => "NÖ",
        OgretimTuru.IkinciOgretim => "İÖ",
        _ => "NÖ+İÖ",
    };

    private static decimal? Yuvarla(decimal? d) => d is { } v ? Math.Round(v, 2, MidpointRounding.AwayFromZero) : null;

    private static decimal Yuvarla(decimal d) => Math.Round(d, 2, MidpointRounding.AwayFromZero);

    private static XLCellValue Deger(decimal? d) => d is { } v ? Yuvarla(v) : Yok;

    private static string Puan(decimal p) => Yuvarla(p).ToString("0.##", Tr);
}
