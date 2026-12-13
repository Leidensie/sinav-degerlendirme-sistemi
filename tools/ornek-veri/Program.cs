using Sds.Application.PuanListesi;
using Sds.Domain;
using Sds.Domain.Optik;
using Sds.Infrastructure.Dosyalar;
using Sds.OrnekVeri;

// Kullanım:
//   dotnet run -- uret [--tohum 2026] [--cikti <klasör>]
//   dotnet run -- oku optik|sinif <dosya>
//   dotnet run -- oku puan|eknot <dosya> [--sutun <no>]
//   dotnet run -- bologna [--cikti <dosya>]
var komut = args.FirstOrDefault() ?? "uret";
try
{
    return komut switch
    {
        "uret" => Uret(args.Skip(1).ToArray()),
        "bologna" => Bologna(args.Skip(1).ToArray()),
        "oku" when args.Length >= 3 => await Oku(args[1], args[2], args.Skip(3).ToArray()),
        _ => Yardim(),
    };
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or Sds.Domain.IsKuraliHatasi or FormatException)
{
    Console.Error.WriteLine($"Hata: {e.Message}");
    return 1;
}

static int Yardim()
{
    Console.WriteLine("""
        Sahte test verisi üretici ve dosya okuyucu denemesi.

          uret [--tohum N] [--cikti KLASOR]       Örnek dosyaları üretir (varsayılan: tools/ornek-veri/cikti)
          oku optik DOSYA                         Optik .txt dosyasını varsayılan optik form ayarıyla okur
          oku sinif DOSYA                         Sınıf listesi .xlsx okur
          oku puan|eknot DOSYA [--sutun N]        Puan / ek not listesini okur
          bologna [--cikti DOSYA]                 Örnek dolu ders verisi şablonu (varsayılan: tools/ornek-veri/bologna/)
        """);
    return 2;
}

static string? Secenek(string[] args, string ad)
{
    var i = Array.IndexOf(args, ad);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static int Uret(string[] args)
{
    var tohum = Secenek(args, "--tohum") is { } t ? int.Parse(t) : OrnekVeriUretici.VarsayilanTohum;
    var cikti = Path.GetFullPath(Secenek(args, "--cikti") ?? VarsayilanCikti());
    Directory.CreateDirectory(cikti);

    var veri = OrnekVeriUretici.Uret(tohum);
    foreach (var (ad, icerik) in OrnekVeriYazici.Dosyalar(veri))
    {
        File.WriteAllBytes(Path.Combine(cikti, ad), icerik);
        Console.WriteLine($"  {ad,-28} {icerik.Length,8:N0} bayt");
    }

    Console.WriteLine($"Örnek veri üretildi (tohum {tohum}): {cikti}");
    Console.WriteLine("Özel durumlar için OZET.md dosyasına bakın.");
    return 0;
}

// Proje klasörünü bin/<yapılandırma>/net8.0'dan yukarı çıkarak bulur; bulamazsa çalışma klasörü kullanılır.
static int Bologna(string[] args)
{
    var dosya = Path.GetFullPath(Secenek(args, "--cikti")
        ?? Path.Combine(Path.GetDirectoryName(VarsayilanCikti())!, "bologna", OrnekDersVerisi.DosyaAdi));
    Directory.CreateDirectory(Path.GetDirectoryName(dosya)!);
    var icerik = ExcelDersVeriKaynagi.Yaz(OrnekDersVerisi.Olustur()).Icerik;
    File.WriteAllBytes(dosya, icerik);
    Console.WriteLine($"Örnek ders verisi şablonu: {dosya} ({icerik.Length:N0} bayt)");
    return 0;
}

static string VarsayilanCikti()
{
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
    {
        if (File.Exists(Path.Combine(d.FullName, "Sds.OrnekVeri.csproj")))
        {
            return Path.Combine(d.FullName, "cikti");
        }
    }

    return "cikti";
}

static async Task<int> Oku(string tur, string yol, string[] args)
{
    await using var dosya = File.OpenRead(yol);
    switch (tur)
    {
        case "optik":
        {
            var s = await new OptikParser().AyristirAsync(dosya, OptikFormatAyari.Varsayilan);
            Console.WriteLine($"Kodlama: {s.Kodlama} · Kayıt: {s.Kayitlar.Count} · Soru sayısı: {s.SoruSayisi} · Numarası boş: {s.BosNumaraSayisi}");
            foreach (var k in s.Kayitlar)
            {
                Console.WriteLine($"  {k.SatirNo,4}  {k.OgrenciNo,-10} {k.Kitapcik ?? "?",-2} {k.AdSoyad,-22} {k.Cevaplar}");
            }

            return Mesajlar(s.Hatalar, s.Uyarilar);
        }
        case "sinif":
        {
            var s = await new SinifListesiOkuyucu().OkuAsync(dosya);
            Console.WriteLine($"Sayfa: {s.SayfaAdi} · Başlık satırı: {s.BaslikSatiri} · Öğrenci: {s.Ogrenciler.Count}");
            foreach (var o in s.Ogrenciler)
            {
                Console.WriteLine($"  {o.SatirNo,4}  {o.OgrenciNo,-10} {o.AdSoyad}");
            }

            return Mesajlar(s.Hatalar, s.Uyarilar);
        }
        case "puan" or "eknot":
        {
            var secenekler = tur switch
            {
                "eknot" => PuanListesiSecenekleri.EkNot,
                _ => PuanListesiSecenekleri.SinavPuani,
            };
            if (Secenek(args, "--sutun") is { } sutun)
            {
                secenekler = secenekler with { DegerSutunu = int.Parse(sutun) };
            }

            var s = await new PuanListesiOkuyucu().OkuAsync(dosya, secenekler);
            Console.WriteLine($"Sayfa: {s.SayfaAdi} · Başlık satırı: {s.BaslikSatiri} · Değer sütunu: {s.DegerSutunu?.ToString() ?? "-"} · " +
                              $"Soru sayısı: {s.SoruSayisi} · Satır: {s.Satirlar.Count}");
            if (s.SutunSecimiGerekli)
            {
                Console.WriteLine("Sütunlar: " + string.Join(", ", s.Sutunlar.Select(c => $"{c.No}={c.Baslik}")) + "  (--sutun N ile seçin)");
            }

            foreach (var p in s.Satirlar)
            {
                var sorular = p.SoruPuanlari.Count > 0 ? "  [" + string.Join(" ", p.SoruPuanlari.Select(x => x?.ToString("0.#") ?? "-")) + "]" : "";
                Console.WriteLine($"  {p.SatirNo,4}  {p.OgrenciNo,-10} {p.AdSoyad,-26} {p.Puan?.ToString("0.##") ?? "girmedi",7}{sorular}");
            }

            return Mesajlar(s.Hatalar, s.Uyarilar);
        }
        default:
            return Yardim();
    }
}

static int Mesajlar(IReadOnlyList<DosyaMesaji> hatalar, IReadOnlyList<DosyaMesaji> uyarilar)
{
    foreach (var u in uyarilar)
    {
        Console.WriteLine($"UYARI  {u}");
    }

    foreach (var h in hatalar)
    {
        Console.WriteLine($"HATA   {h}");
    }

    Console.WriteLine($"{hatalar.Count} hata, {uyarilar.Count} uyarı.");
    return hatalar.Count == 0 ? 0 : 1;
}
