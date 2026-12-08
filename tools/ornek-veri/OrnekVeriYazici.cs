using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using NPOI.HSSF.UserModel;
using Sds.Domain.Optik;

namespace Sds.OrnekVeri;

/// <summary>
/// Veri setinden dosyaları bellekte üretir (dosya adı → içerik). Optik satırları verilen format ayarına göre dizilir.
/// <c>optik.txt</c> ve <c>sinif-listesi.xlsx</c> hocanın verdiği gerçek dosyaların biçimindedir.
/// </summary>
public static class OrnekVeriYazici
{
    /// <summary>Gerçek optik formda cevap alanı 100 soruluk; satırlar bu genişliğe kadar boşlukla doldurulur.</summary>
    public const int CevapAlaniGenisligi = 100;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    static OrnekVeriYazici() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static IReadOnlyDictionary<string, byte[]> Dosyalar(OrnekVeriSeti veri, OptikFormatAyari? ayar = null)
    {
        ayar ??= OptikFormatAyari.Varsayilan;
        var optikSatirlari = veri.OptikSatirlari.Select(s => OptikSatiriYaz(s, ayar)).ToList();

        // Gerçek dosya: UTF-8 (BOM yok), CRLF, satır sonları boşlukla dolu, yalnızca son satır kırpılmış ve sonunda satır sonu yok.
        var gercekBicim = optikSatirlari.Select((s, i) => i == optikSatirlari.Count - 1 ? s.TrimEnd() : s);
        var subeler = veri.Ogrenciler.GroupBy(o => o.Sube).OrderBy(g => g.Key).ToList();

        return new Dictionary<string, byte[]>
        {
            ["optik.txt"] = new UTF8Encoding(false).GetBytes(string.Join("\r\n", gercekBicim)),
            // Eski okuyucu yazılımları Windows-1254 üretebilir; kodlama algılamayı denemek için (satır sonu boşlukları kırpılmış).
            ["optik-1254.txt"] = Encoding.GetEncoding(1254).GetBytes(string.Join("\r\n", optikSatirlari.Select(s => s.TrimEnd())) + "\r\n"),
            ["optik-hatali-satir.txt"] = new UTF8Encoding(false).GetBytes(string.Join("\n", HataliSatirli(veri, optikSatirlari)) + "\n"),
            ["cevap-anahtari.txt"] = Encoding.UTF8.GetBytes(CevapAnahtariMetni(veri)),
            ["sinif-listesi.xlsx"] = GercekSinifListesi(veri.Ogrenciler),
            ["sinif-listesi-obis.xlsx"] = SinifListesi(veri.Ogrenciler, "Tüm Şubeler", ayriAdSoyad: true, sayisalNo: false),
            ["sinif-listesi-sube-1.xlsx"] = SinifListesi(subeler[0].ToList(), "1. Şube", ayriAdSoyad: false, sayisalNo: false),
            ["sinif-listesi-sube-2.xlsx"] = SinifListesi(subeler[1].ToList(), "2. Şube", ayriAdSoyad: true, sayisalNo: true),
            ["sinif-listesi-eski.xls"] = SinifListesiXls(veri.Ogrenciler),
            ["proje-notlari.xlsx"] = ProjeNotlari(veri),
            ["acik-uclu-puanlar.xlsx"] = AcikUcluPuanlar(veri),
            ["acik-uclu-yalniz-puan.xlsx"] = AcikUcluYalnizPuan(veri),
            ["gano.xlsx"] = Gano(veri),
            ["OZET.md"] = Encoding.UTF8.GetBytes(OzetMetni(veri)),
        };
    }

    /// <summary><c>optik-hatali-satir.txt</c>'de kesilen satırın 0 tabanlı yeri: numarası doğru, özel durumu olmayan ilk öğrenci (10. satırdan sonra).</summary>
    public static int KesikSatirIndeksi(OrnekVeriSeti veri) =>
        veri.OptikSatirlari.Select((s, i) => (s, i))
            .First(x => x.i >= 9 && x.s.Ogrenci is { } o && x.s.No == o.No && !veri.KucukHarfliCevaplilar.Contains(o)).i;

    /// <summary>Kesik satırda yalnızca numara, sınav türü, kitapçık ve adın başı kalır (cevaplar yok).</summary>
    public const int KesikSatirUzunlugu = 30;

    private static IEnumerable<string> HataliSatirli(OrnekVeriSeti veri, IReadOnlyList<string> satirlar)
    {
        var kesik = KesikSatirIndeksi(veri);
        return satirlar.Select((s, i) => i == kesik ? s[..KesikSatirUzunlugu] : s);
    }

    public static string OptikSatiriYaz(OptikSatiri satir, OptikFormatAyari ayar)
    {
        var uzunluk = new[]
        {
            ayar.CevapBaslangic + satir.Cevaplar.Length,
            (ayar.CevapBitis + 1) ?? ayar.CevapBaslangic + CevapAlaniGenisligi,
            new[] { ayar.OgrenciNo, ayar.AdSoyad, ayar.Kitapcik, ayar.SinavTuru }.OfType<AlanAraligi>().Max(a => a.Bitis + 1),
        }.Max();
        var tampon = new string(' ', uzunluk).ToCharArray();

        void Yerlestir(AlanAraligi? alan, string deger)
        {
            if (alan is null)
            {
                return;
            }

            var kesik = deger.Length > alan.Uzunluk ? deger[..alan.Uzunluk] : deger;
            kesik.CopyTo(0, tampon, alan.Baslangic, kesik.Length);
        }

        Yerlestir(ayar.OgrenciNo, satir.No);
        Yerlestir(ayar.SinavTuru, satir.AnahtarSatiri ? string.Empty : "1");
        Yerlestir(ayar.AdSoyad, satir.AdSoyad);
        Yerlestir(ayar.Kitapcik, satir.Kitapcik.ToString());
        satir.Cevaplar.CopyTo(0, tampon, ayar.CevapBaslangic, satir.Cevaplar.Length);

        // Gerçek okuyucu satırı cevap alanının sonuna kadar boşlukla doldurur.
        return new string(tampon);
    }

    /// <summary>
    /// Hocanın verdiği gerçek sınıf listesinin biçimi: 1. satırda <c>OGRENCINO</c>, <c>ADSOYAD</c>, <c>SINAVNOTU</c> (boş),
    /// numaralar sayı hücresi (Genel biçim), ad soyad büyük harf, numaraya göre sıralı. Baştaki sıfırlı numaralar sayı olarak
    /// sıfırını kaybedeceği için yalnızca onlar <c>000000000</c> biçimlidir.
    /// </summary>
    private static byte[] GercekSinifListesi(IReadOnlyList<OrnekOgrenci> ogrenciler) =>
        Kaydet(kitap =>
        {
            var s = kitap.AddWorksheet("Sayfa1");
            s.Cell(1, 1).SetValue("OGRENCINO");
            s.Cell(1, 2).SetValue("ADSOYAD");
            s.Cell(1, 3).SetValue("SINAVNOTU");
            s.Row(1).Style.Font.Bold = true;
            var r = 2;
            foreach (var o in ogrenciler.OrderBy(o => o.No, StringComparer.Ordinal))
            {
                s.Cell(r, 1).SetValue(long.Parse(o.No, CultureInfo.InvariantCulture));
                if (o.No.StartsWith('0'))
                {
                    s.Cell(r, 1).Style.NumberFormat.Format = new string('0', o.No.Length);
                }

                s.Cell(r, 2).SetValue(o.AdSoyad.ToUpper(Turkce));
                r++;
            }

            s.Columns().AdjustToContents();
        });

    private static byte[] Kaydet(Action<XLWorkbook> hazirla)
    {
        using var kitap = new XLWorkbook();
        hazirla(kitap);
        using var akis = new MemoryStream();
        kitap.SaveAs(akis);
        return akis.ToArray();
    }

    /// <summary>OBİS çıktısına benzer: üstte başlık bloğu, sonra tablo. Sütun düzenleri bilerek farklıdır.</summary>
    private static byte[] SinifListesi(IReadOnlyList<OrnekOgrenci> ogrenciler, string sube, bool ayriAdSoyad, bool sayisalNo) =>
        Kaydet(kitap =>
        {
            var s = kitap.AddWorksheet("Sınıf Listesi");
            s.Cell(1, 1).SetValue("T.C. SELÇUK ÜNİVERSİTESİ");
            s.Cell(2, 1).SetValue("Teknoloji Fakültesi – Bilgisayar Mühendisliği");
            s.Cell(3, 1).SetValue($"BIL101 Programlamaya Giriş · 2026-2027 Güz · {sube}");
            const int baslik = 5;

            // 2. şube düzeni: "No" sıra numarasıdır, öğrenci numarası "Numarası" sütunundadır.
            string[] basliklar = (ayriAdSoyad, sayisalNo) switch
            {
                (true, true) => ["No", "Numarası", "Adı", "Soyadı", "Program"],
                (true, false) => ["Sıra No", "Öğrenci No", "Adı", "Soyadı", "Program"],
                _ => ["Sıra No", "Öğrenci No", "Adı Soyadı", "Program"],
            };
            for (var c = 0; c < basliklar.Length; c++)
            {
                s.Cell(baslik, c + 1).SetValue(basliklar[c]);
            }

            s.Row(baslik).Style.Font.Bold = true;
            for (var i = 0; i < ogrenciler.Count; i++)
            {
                var o = ogrenciler[i];
                var r = baslik + 1 + i;
                s.Cell(r, 1).SetValue(i + 1);
                if (sayisalNo)
                {
                    s.Cell(r, 2).SetValue(long.Parse(o.No, CultureInfo.InvariantCulture));
                    s.Cell(r, 2).Style.NumberFormat.Format = new string('0', o.No.Length);
                }
                else
                {
                    s.Cell(r, 2).SetValue(o.No);
                }

                var c = 3;
                if (ayriAdSoyad)
                {
                    s.Cell(r, c++).SetValue(o.Ad);
                    s.Cell(r, c++).SetValue(o.Soyad);
                }
                else
                {
                    s.Cell(r, c++).SetValue(o.AdSoyad);
                }

                s.Cell(r, c).SetValue("Bilgisayar Mühendisliği (NÖ)");
            }

            s.Cell(baslik + ogrenciler.Count + 2, 1).SetValue($"Toplam öğrenci sayısı: {ogrenciler.Count}");
            s.Columns().AdjustToContents();
        });

    /// <summary>Eski OBİS çıktısı gibi Excel 97-2003 (.xls); numaralar "000000000" biçimli sayı hücresi.</summary>
    private static byte[] SinifListesiXls(IReadOnlyList<OrnekOgrenci> ogrenciler)
    {
        var kitap = new HSSFWorkbook();
        var s = kitap.CreateSheet("Sınıf Listesi");
        var noBicimi = kitap.CreateCellStyle();
        noBicimi.DataFormat = kitap.CreateDataFormat().GetFormat("000000000");

        s.CreateRow(0).CreateCell(0).SetCellValue("T.C. SELÇUK ÜNİVERSİTESİ");
        s.CreateRow(1).CreateCell(0).SetCellValue("BIL101 Programlamaya Giriş · 2026-2027 Güz · Tüm Şubeler");
        const int baslik = 4; // 0 tabanlı: Excel'de 5. satır
        var basliklar = s.CreateRow(baslik);
        string[] adlar = ["Sıra No", "Öğrenci No", "Adı", "Soyadı", "Program"];
        for (var c = 0; c < adlar.Length; c++)
        {
            basliklar.CreateCell(c).SetCellValue(adlar[c]);
        }

        for (var i = 0; i < ogrenciler.Count; i++)
        {
            var o = ogrenciler[i];
            var satir = s.CreateRow(baslik + 1 + i);
            satir.CreateCell(0).SetCellValue(i + 1);
            var no = satir.CreateCell(1);
            no.SetCellValue(long.Parse(o.No, CultureInfo.InvariantCulture));
            no.CellStyle = noBicimi;
            satir.CreateCell(2).SetCellValue(o.Ad);
            satir.CreateCell(3).SetCellValue(o.Soyad);
            satir.CreateCell(4).SetCellValue("Bilgisayar Mühendisliği (NÖ)");
        }

        s.CreateRow(baslik + ogrenciler.Count + 2).CreateCell(0).SetCellValue($"Toplam öğrenci sayısı: {ogrenciler.Count}");
        using var akis = new MemoryStream();
        kitap.Write(akis);
        return akis.ToArray();
    }

    private static byte[] ProjeNotlari(OrnekVeriSeti veri) => Kaydet(kitap =>
    {
        var s = kitap.AddWorksheet("Proje");
        s.Cell(1, 1).SetValue("OGRENCINO");
        s.Cell(1, 2).SetValue("ADSOYAD");
        s.Cell(1, 3).SetValue("SINAVNOTU");
        for (var i = 0; i < veri.ProjeNotlari.Count; i++)
        {
            var (no, adSoyad, not) = veri.ProjeNotlari[i];
            s.Cell(i + 2, 1).SetValue(no);
            s.Cell(i + 2, 2).SetValue(adSoyad);
            s.Cell(i + 2, 3).SetValue(not);
        }

        s.Columns().AdjustToContents();
    });

    /// <summary>
    /// Açık uçlu puan listesi, gerçek sınıf listesi biçiminde (karar verildi): 1. satırda <c>OGRENCINO</c>, <c>ADSOYAD</c>,
    /// <c>S1..Sn</c>, <c>SINAVNOTU</c>; numaralar sayı hücresi. Girmeyenlerin hücreleri boş, biri "GR" yazılı; bir satırda SINAVNOTU
    /// bilerek 5 puan fazla (soru toplamıyla uyuşmazlık uyarısı için).
    /// </summary>
    private static byte[] AcikUcluPuanlar(OrnekVeriSeti veri) => Kaydet(kitap =>
    {
        var s = kitap.AddWorksheet("Sayfa1");
        s.Cell(1, 1).SetValue("OGRENCINO");
        s.Cell(1, 2).SetValue("ADSOYAD");
        for (var q = 0; q < veri.AcikUcluSoruSayisi; q++)
        {
            s.Cell(1, 3 + q).SetValue($"S{q + 1}");
        }

        var notSutunu = 3 + veri.AcikUcluSoruSayisi;
        s.Cell(1, notSutunu).SetValue("SINAVNOTU");
        s.Row(1).Style.Font.Bold = true;

        var r = 1;
        foreach (var o in veri.Ogrenciler.OrderBy(o => o.No, StringComparer.Ordinal))
        {
            r++;
            NumaraYaz(s.Cell(r, 1), o.No);
            s.Cell(r, 2).SetValue(o.AdSoyad.ToUpper(Turkce));
            if (veri.AcikUcluPuanlar[o.No] is not { } puanlar)
            {
                if (o == veri.Girmeyenler[0])
                {
                    s.Cell(r, notSutunu).SetValue("GR");
                }

                continue;
            }

            for (var q = 0; q < puanlar.Length; q++)
            {
                s.Cell(r, 3 + q).SetValue(puanlar[q]);
            }

            s.Cell(r, notSutunu).SetValue(puanlar.Sum() + (o == veri.ToplamiHataliOgrenci ? 5 : 0));
        }

        s.Columns().AdjustToContents();
    });

    /// <summary>Yalnız toplam puan (soru bazlı yok): OGRENCINO, ADSOYAD, SINAVNOTU; girmeyenler "G" ve boş.</summary>
    private static byte[] AcikUcluYalnizPuan(OrnekVeriSeti veri) => Kaydet(kitap =>
    {
        var s = kitap.AddWorksheet("Sayfa1");
        s.Cell(1, 1).SetValue("OGRENCINO");
        s.Cell(1, 2).SetValue("ADSOYAD");
        s.Cell(1, 3).SetValue("SINAVNOTU");
        s.Row(1).Style.Font.Bold = true;
        var r = 1;
        foreach (var o in veri.Ogrenciler.OrderBy(o => o.No, StringComparer.Ordinal))
        {
            r++;
            NumaraYaz(s.Cell(r, 1), o.No);
            s.Cell(r, 2).SetValue(o.AdSoyad.ToUpper(Turkce));
            if (veri.AcikUcluPuanlar[o.No] is { } puanlar)
            {
                s.Cell(r, 3).SetValue(puanlar.Sum());
            }
            else if (o == veri.Girmeyenler[0])
            {
                s.Cell(r, 3).SetValue("G");
            }
        }

        s.Columns().AdjustToContents();
    });

    /// <summary>Gerçek listelerdeki gibi numara sayı hücresi; baştaki sıfırlı numaralar "000000000" biçimli.</summary>
    private static void NumaraYaz(IXLCell hucre, string no)
    {
        hucre.SetValue(long.Parse(no, CultureInfo.InvariantCulture));
        if (no.StartsWith('0'))
        {
            hucre.Style.NumberFormat.Format = new string('0', no.Length);
        }
    }

    private static byte[] Gano(OrnekVeriSeti veri) => Kaydet(kitap =>
    {
        var s = kitap.AddWorksheet("GANO");
        s.Cell(1, 1).SetValue("OGRENCINO");
        s.Cell(1, 2).SetValue("GANO");
        var i = 2;
        foreach (var o in veri.Ogrenciler)
        {
            s.Cell(i, 1).SetValue(o.No);
            s.Cell(i, 2).SetValue(veri.Ganolar[o.No]);
            s.Cell(i, 2).Style.NumberFormat.Format = "0.00";
            i++;
        }
    });

    private static string CevapAnahtariMetni(OrnekVeriSeti veri)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Cevap anahtarları ({veri.SoruSayisi} soru). Adım 2'de \"Metin olarak yapıştır\" ile girilebilir.");
        sb.AppendLine($"A: {veri.AnahtarA}");
        sb.AppendLine($"B: {veri.AnahtarB}");
        sb.AppendLine();
        sb.AppendLine("# Kitapçık soru eşleştirmesi (B sorusu → A sorusu, 1 tabanlı)");
        for (var j = 0; j < veri.BdenAya.Count; j++)
        {
            sb.AppendLine($"B{j + 1} → A{veri.BdenAya[j] + 1}");
        }

        return sb.ToString();
    }

    private static string OzetMetni(OrnekVeriSeti veri)
    {
        string Ogr(OrnekOgrenci o) => $"{o.No} {o.AdSoyad}";
        var sb = new StringBuilder();
        sb.AppendLine("# Örnek veri özeti");
        sb.AppendLine();
        sb.AppendLine($"Tohum: {veri.Tohum}. Tüm adlar rastgele birleştirilmiştir, gerçek kişilere ait değildir.");
        sb.AppendLine();
        sb.AppendLine("## Dosyalar");
        sb.AppendLine($"- `sinif-listesi.xlsx`: {veri.Ogrenciler.Count} öğrenci, gerçek dosya biçimi: 1. satırda OGRENCINO, ADSOYAD, SINAVNOTU (boş); numaralar sayı hücresi, numaraya göre sıralı.");
        sb.AppendLine($"- `sinif-listesi-obis.xlsx`: aynı {veri.Ogrenciler.Count} öğrenci, OBİS benzeri başlık bloğu (Adı / Soyadı ayrı sütun, numaralar metin).");
        sb.AppendLine("- `sinif-listesi-sube-1.xlsx`, `sinif-listesi-sube-2.xlsx`: aynı öğrenciler iki şubeye bölünmüş. " +
                      "1. şubede \"Adı Soyadı\" tek sütun; 2. şubede \"No\" sıra numarası, öğrenci numarası \"Numarası\" sütununda ve sayı olarak (000000000 biçimli).");
        sb.AppendLine($"- `sinif-listesi-eski.xls`: aynı {veri.Ogrenciler.Count} öğrenci, eski Excel 97-2003 biçimi; numaralar sayı hücresi (000000000 biçimli).");
        sb.AppendLine($"- `optik.txt`: gerçek dosya biçimi (UTF-8, BOM yok, CRLF, satırlar {CevapAlaniGenisligi} soruluk cevap alanının sonuna kadar boşlukla dolu, son satırda satır sonu yok); " +
                      $"{veri.OptikSatirlari.Count} satır, A/B kitapçık, {veri.SoruSayisi} soru, varsayılan optik form ayarı.");
        sb.AppendLine("- `optik-1254.txt`: aynı satırlar Windows-1254 kodlamasıyla (satır sonu boşlukları kırpılmış), kodlama algılamayı denemek için.");
        var kesik = veri.OptikSatirlari[KesikSatirIndeksi(veri)];
        sb.AppendLine($"- `optik-hatali-satir.txt` (UTF-8): `optik.txt`'nin aynısı, yalnızca {KesikSatirIndeksi(veri) + 1}. satır kesik (cevapları yok) — gerçekte {Ogr(kesik.Ogrenci!)}. " +
                      "Satır okunamadığı için bu öğrenci eşleştirmede \"girmedi\" görünür ve hatalı satır uyarısı alır.");
        sb.AppendLine("- `cevap-anahtari.txt`: A ve B anahtarları, B→A soru eşleştirmesi.");
        sb.AppendLine($"- `proje-notlari.xlsx`: OGRENCINO, ADSOYAD, SINAVNOTU ({veri.ProjeNotlari.Count} satır; son satır sınıf listesinde olmayan bir numara).");
        sb.AppendLine($"- `acik-uclu-puanlar.xlsx`: gerçek liste biçiminde OGRENCINO, ADSOYAD, S1..S{veri.AcikUcluSoruSayisi} (soru başına {veri.AcikUcluSoruPuani:0} puan, yarım puanlar var), SINAVNOTU; girmeyenlerin hücreleri boş (biri \"GR\").");
        sb.AppendLine("- `acik-uclu-yalniz-puan.xlsx`: OGRENCINO, ADSOYAD, SINAVNOTU (soru bazlı puan yok → çıktı analizi \"hesaplanamadı\"); girmeyenler boş ve \"G\".");
        sb.AppendLine("- `gano.xlsx`: OGRENCINO, GANO (1,60–3,90).");
        sb.AppendLine();
        sb.AppendLine("## Optik dosyasındaki özel durumlar");
        sb.AppendLine($"- Cevap anahtarı satırları: {veri.AnahtarSatirNo('A')}. satır (A) ve {veri.AnahtarSatirNo('B')}. satır (B); numara `000000000`, ad ve sınav türü boş. " +
                      "Öğrenci sayılmazlar; 2. adımda kitapçıklarına göre ön seçili gelirler.");
        var gecici = 0;
        foreach (var o in veri.NumarasiBosOlanlar.OrderBy(veri.SatirNo))
        {
            sb.AppendLine($"- Numarası boş: {veri.SatirNo(o)}. satır (sistem BOS-{++gecici:D2} verir), gerçekte {Ogr(o)}.");
        }

        sb.AppendLine($"- Hatalı numara: {veri.SatirNo(veri.HataliNumarali)}. satırda `{veri.HataliNumara}` yazıyor, gerçekte {Ogr(veri.HataliNumarali)} (baştaki hane farklı).");
        sb.AppendLine($"- Okunamayan hane: {veri.SatirNo(veri.OkunamayanHaneli)}. satırda `{veri.OkunamayanHaneliNumara}` yazıyor, gerçekte {Ogr(veri.OkunamayanHaneli)}.");
        foreach (var o in veri.Girmeyenler)
        {
            sb.AppendLine($"- Sınava girmedi (optikte yok): {Ogr(o)}.");
        }

        foreach (var o in veri.KucukHarfliCevaplilar)
        {
            sb.AppendLine($"- Cevaplarında küçük harf var: {veri.SatirNo(o)}. satır ({Ogr(o)}).");
        }

        sb.AppendLine("- Boş cevaplar boşluk, çift işaretlemeler `*` olarak yazılmıştır.");
        sb.AppendLine($"- Baştaki sıfırlı numaralar: {string.Join(", ", veri.Ogrenciler.Where(o => o.No.StartsWith('0')).Select(Ogr))}.");
        sb.AppendLine();
        sb.AppendLine("## Açık uçlu listede");
        sb.AppendLine($"- \"Toplam\" sütunu bilerek 5 puan fazla yazılan öğrenci: {Ogr(veri.ToplamiHataliOgrenci)}.");
        sb.AppendLine();
        sb.AppendLine("## Beklenen eşleştirme sonucu");
        var katilan = veri.OgrenciSatiriSayisi;
        sb.AppendLine($"- Optikte {katilan} öğrenci satırı + {veri.AnahtarSatiriSayisi} anahtar satırı. Numarayla doğrudan eşleşen: {katilan - veri.NumarasiBosOlanlar.Count - 2}.");
        sb.AppendLine($"- Benzer numara önerisi: 1 (`{veri.HataliNumara}` ↔ `{veri.HataliNumarali.No}`). " +
                      $"Okunamayan hane önerisi: 1 (`{veri.OkunamayanHaneliNumara}` ↔ `{veri.OkunamayanHaneli.No}`). " +
                      $"Ad benzerliği önerisi: {veri.NumarasiBosOlanlar.Count} (BOS-01, BOS-02).");
        sb.AppendLine($"- Girmedi: {veri.Girmeyenler.Count}. Toplam / Giren: {veri.Ogrenciler.Count} / {katilan}.");
        return sb.ToString().Replace("\r\n", "\n");
    }
}
