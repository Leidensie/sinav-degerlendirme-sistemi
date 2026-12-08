using System.Globalization;

namespace Sds.OrnekVeri;

/// <summary>
/// GEREKSINIMLER §15'teki sahte veri setini üretir: 110 öğrenci (2 şube), A/B kitapçıklı 25 soruluk optik
/// (en üstte A ve B cevap anahtarı satırları, 2 numarası boş, 1 hatalı numara, 1 okunamayan haneli numara, 2 girmeyen),
/// proje notu, soru bazlı açık uçlu puanlar ve GANO. Dosya biçimleri hocanın verdiği gerçek dosyalarınkiyle aynıdır.
/// Aynı tohum her zaman aynı veriyi üretir.
/// </summary>
public static class OrnekVeriUretici
{
    public const int VarsayilanTohum = 2026;
    public const int OgrenciSayisi = 110;
    public const int CoktanSecmeliSoruSayisi = 25;
    public const int AcikUcluSoruSayisi = 10;
    public const string AnahtarNumarasi = "000000000";

    /// <summary>Okunamayan haneli numarada boş bırakılan hanenin 0 tabanlı yeri.</summary>
    public const int OkunamayanHane = 1;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    public static OrnekVeriSeti Uret(int tohum = VarsayilanTohum)
    {
        var rastgele = new Random(tohum);
        var ogrenciler = OgrencileriUret(rastgele);

        var anahtarA = new string(Enumerable.Range(0, CoktanSecmeliSoruSayisi).Select(_ => "ABCDE"[rastgele.Next(5)]).ToArray());
        var bdenAya = Enumerable.Range(0, CoktanSecmeliSoruSayisi).OrderBy(_ => rastgele.Next()).ToArray();
        var anahtarB = new string(bdenAya.Select(a => anahtarA[a]).ToArray());
        var zorluk = Enumerable.Range(0, CoktanSecmeliSoruSayisi).Select(_ => rastgele.NextDouble() * 0.5 - 0.25).ToArray();

        // Özel durumlar: rastgele ama birbirinden farklı öğrenciler. Baştaki sıfırlı numaralar (ilk iki öğrenci)
        // bu durumların dışında tutulur ki sınıf listesi–optik eşleşmesi onlarda da denensin.
        var karisik = ogrenciler.Skip(2).OrderBy(_ => rastgele.Next()).ToList();
        var girmeyenler = karisik.Take(2).ToList();
        var numarasiBoslar = karisik.Skip(2).Take(2).ToList();
        var hataliNumarali = karisik.Skip(4).First(o => o.No[0] != '0');
        var kucukHarfliler = karisik.Skip(5).Take(2).ToList();
        var hataliNumara = "0" + hataliNumarali.No[1..]; // baştaki hane yanlış işaretlenmiş

        // Gerçek dosyadaki "2433120 5" gibi: bir hane okunamamış (boşluk). Yıl hanesi seçilir ki joker tek numarayla tutsun.
        var okunamayanHaneli = karisik.Skip(7).First(o => o.No[0] != '0' && !kucukHarfliler.Contains(o));
        var okunamayanHaneliNumara = okunamayanHaneli.No[..OkunamayanHane] + " " + okunamayanHaneli.No[(OkunamayanHane + 1)..];

        var yetenek = ogrenciler.ToDictionary(o => o, _ => Math.Clamp(Normal(rastgele, 0.55, 0.18), 0.08, 0.97));
        var satirlar = new List<OptikSatiri>();
        foreach (var ogrenci in ogrenciler.Except(girmeyenler).OrderBy(_ => rastgele.Next()))
        {
            var kitapcik = rastgele.Next(2) == 0 ? 'A' : 'B';
            var cevaplar = new char[CoktanSecmeliSoruSayisi];
            for (var j = 0; j < cevaplar.Length; j++)
            {
                var aSorusu = kitapcik == 'A' ? j : bdenAya[j];
                var dogru = anahtarA[aSorusu];
                var p = Math.Clamp(yetenek[ogrenci] - zorluk[aSorusu], 0.02, 0.98);
                cevaplar[j] = rastgele.NextDouble() < p
                    ? dogru
                    : rastgele.NextDouble() switch
                    {
                        < 0.10 => ' ',
                        < 0.15 => '*',
                        _ => "ABCDE".Where(c => c != dogru).ElementAt(rastgele.Next(4)),
                    };
            }

            if (kucukHarfliler.Contains(ogrenci))
            {
                var j = Array.FindIndex(cevaplar, char.IsLetter);
                if (j >= 0)
                {
                    cevaplar[j] = char.ToLowerInvariant(cevaplar[j]);
                }
            }

            var no = numarasiBoslar.Contains(ogrenci) ? string.Empty
                : ogrenci == hataliNumarali ? hataliNumara
                : ogrenci == okunamayanHaneli ? okunamayanHaneliNumara
                : ogrenci.No;
            satirlar.Add(new OptikSatiri(no, ogrenci.AdSoyad.ToUpper(Turkce), kitapcik, new string(cevaplar), ogrenci));
        }

        // Gerçek dosyadaki gibi: en üstte her kitapçığın anahtar satırı (numara 000000000, ad ve sınav türü boş).
        satirlar.Insert(0, new OptikSatiri(AnahtarNumarasi, string.Empty, 'A', anahtarA, null));
        satirlar.Insert(1, new OptikSatiri(AnahtarNumarasi, string.Empty, 'B', anahtarB, null));

        var katilanlar = ogrenciler.Except(girmeyenler).ToList();
        var projeNotlari = katilanlar
            .Select(o => (o.No, o.AdSoyad.ToUpper(Turkce), Not: rastgele.Next(40, 101)))
            .Append(("249999999", "LİSTEDE OLMAYAN ÖĞRENCİ", 80))
            .ToList();

        const decimal soruPuani = 10m;
        var acikUclu = ogrenciler.ToDictionary(o => o.No, o => girmeyenler.Contains(o)
            ? null
            : Enumerable.Range(0, AcikUcluSoruSayisi)
                .Select(_ => Math.Round((decimal)Math.Clamp(Normal(rastgele, yetenek[o], 0.2), 0, 1) * soruPuani * 2) / 2)
                .ToArray());
        var toplamiHatali = katilanlar[rastgele.Next(katilanlar.Count)];

        var ganolar = ogrenciler.ToDictionary(o => o.No, _ => Math.Round((decimal)(1.6 + rastgele.NextDouble() * 2.3), 2));

        return new OrnekVeriSeti
        {
            Tohum = tohum,
            SoruSayisi = CoktanSecmeliSoruSayisi,
            Ogrenciler = ogrenciler,
            AnahtarA = anahtarA,
            AnahtarB = anahtarB,
            BdenAya = bdenAya,
            OptikSatirlari = satirlar,
            Girmeyenler = girmeyenler,
            NumarasiBosOlanlar = numarasiBoslar,
            HataliNumarali = hataliNumarali,
            HataliNumara = hataliNumara,
            OkunamayanHaneli = okunamayanHaneli,
            OkunamayanHaneliNumara = okunamayanHaneliNumara,
            KucukHarfliCevaplilar = kucukHarfliler,
            ProjeNotlari = projeNotlari,
            AcikUcluSoruSayisi = AcikUcluSoruSayisi,
            AcikUcluSoruPuani = soruPuani,
            AcikUcluPuanlar = acikUclu,
            ToplamiHataliOgrenci = toplamiHatali,
            Ganolar = ganolar,
        };
    }

    private static List<OrnekOgrenci> OgrencileriUret(Random rastgele)
    {
        var kullanilan = new HashSet<string>();
        var ogrenciler = new List<OrnekOgrenci>();
        for (var i = 0; i < OgrenciSayisi; i++)
        {
            string ad, soyad;
            do
            {
                ad = Isimler.Adlar[rastgele.Next(Isimler.Adlar.Length)];
                if (rastgele.Next(6) == 0)
                {
                    var ikinci = Isimler.IkinciAdlar[rastgele.Next(Isimler.IkinciAdlar.Length)];
                    ad = ikinci == ad ? ad : $"{ad} {ikinci}";
                }

                soyad = Isimler.Soyadlar[rastgele.Next(Isimler.Soyadlar.Length)].ToUpper(Turkce);
            }
            while (!kullanilan.Add($"{ad} {soyad}"));

            // 9 haneli numara: giriş yılı (23/24) + bölüm (3301) + sıra. İlk iki öğrencinin numarası
            // baştaki sıfırların korunduğunu denemek için 0 ile başlar.
            var no = i < 2
                ? $"00330{1090 + i}"
                : $"{(i < 60 ? 23 : 24)}3301{i + 1:D3}";
            ogrenciler.Add(new OrnekOgrenci(no, ad, soyad, Sube: i % 2 == 0 ? 1 : 2));
        }

        return ogrenciler;
    }

    /// <summary>Box–Muller ile normal dağılımlı sayı.</summary>
    private static double Normal(Random rastgele, double ortalama, double sapma)
    {
        var u1 = 1.0 - rastgele.NextDouble();
        var u2 = rastgele.NextDouble();
        return ortalama + sapma * Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
}
