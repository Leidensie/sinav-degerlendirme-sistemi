using Sds.Application.Optik;
using Sds.Domain;
using Sds.Domain.Ogrenciler;
using Sds.Domain.Optik;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Sabit genişlikli optik .txt ayrıştırıcısı (GEREKSINIMLER §7.1). Önce kodlama çözülür, sonra alanlar
/// karakter indisiyle kesilir; böylece UTF-8'de çok baytlı Türkçe harfler konumları kaydırmaz.
/// </summary>
public class OptikParser : IOptikParser
{
    private static readonly string[] SatirSonlari = ["\r\n", "\n", "\r"];

    public async Task<OptikOkumaSonucu> AyristirAsync(Stream dosya, OptikFormatAyari ayar, CancellationToken ct = default)
    {
        var ayarHatalari = ayar.Dogrula();
        if (ayarHatalari.Count > 0)
        {
            throw new IsKuraliHatasi("Optik form ayarı geçersiz: " + string.Join(" ", ayarHatalari));
        }

        using var bellek = new MemoryStream();
        await dosya.CopyToAsync(bellek, ct);
        var (metin, kodlama) = MetinKodlamasi.Coz(bellek.ToArray());
        return Ayristir(metin, kodlama, ayar);
    }

    private static OptikOkumaSonucu Ayristir(string metin, string kodlama, OptikFormatAyari ayar)
    {
        var hatalar = new List<DosyaMesaji>();
        var uyarilar = new List<DosyaMesaji>();
        var hataliSatirlar = new List<HataliOptikSatiri>();
        var hamKayitlar = new List<(int SatirNo, string No, string Ad, string Kitapcik, string? Tur, string Cevap)>();

        var satirlar = metin.Split(SatirSonlari, StringSplitOptions.None);
        for (var i = 0; i < satirlar.Length; i++)
        {
            var satir = satirlar[i];
            if (satir.All(c => char.IsWhiteSpace(c) || char.IsControl(c)))
            {
                continue;
            }

            var satirNo = i + 1;
            if (satir.Length <= ayar.CevapBaslangic)
            {
                var mesaj = $"Satır çok kısa ({satir.Length} karakter); cevaplar {ayar.CevapBaslangic + 1}. karakterden başlamalı. " +
                    "Optik form ayarlarını kontrol edin.";
                hatalar.Add(new DosyaMesaji(satirNo, mesaj));
                hataliSatirlar.Add(HataliSatir(satirNo, satir, ayar, mesaj));
                continue;
            }

            var cevap = ayar.CevapBitis is { } bitis
                ? Alan(satir, new AlanAraligi(ayar.CevapBaslangic, bitis))
                : satir[ayar.CevapBaslangic..].TrimEnd();

            hamKayitlar.Add((
                satirNo,
                Alan(satir, ayar.OgrenciNo),
                Alan(satir, ayar.AdSoyad),
                Alan(satir, ayar.Kitapcik),
                ayar.SinavTuru is null ? null : Alan(satir, ayar.SinavTuru),
                cevap));
        }

        if (hamKayitlar.Count == 0)
        {
            if (hatalar.Count == 0)
            {
                hatalar.Add(new DosyaMesaji(null, "Dosyada okunabilir satır yok."));
            }

            return new OptikOkumaSonucu(kodlama, ayar.SabitSoruSayisi ?? 0, [], hatalar, uyarilar, hataliSatirlar);
        }

        var anahtarlar = hamKayitlar.Where(k => OgrenciNoKurali.AnahtarNumarasiMi(k.No)).ToList();
        var soruSayisi = ayar.SabitSoruSayisi ?? (anahtarlar.Count > 0 ? anahtarlar : hamKayitlar).Max(k => k.Cevap.Length);
        var kayitlar = new List<OptikKaydi>(hamKayitlar.Count);
        var ilkGorulen = new Dictionary<string, int>();
        var bosSayisi = 0;

        foreach (var ham in hamKayitlar)
        {
            var numaraBos = OgrenciNoKurali.BosMu(ham.No);
            // Numara alanı kırpılmaz: numara her zaman alan genişliğindedir (9 hane), bu yüzden baştaki/sondaki boşluk da
            // okunamayan hanedir ve eşleştirmede joker sayılır. Alan tamamen boşsa geçici numara verilir.
            var no = numaraBos ? OgrenciNoKurali.GeciciNumara(++bosSayisi) : ham.No;
            var anahtarSatiri = OgrenciNoKurali.AnahtarNumarasiMi(no);

            if (!numaraBos && !anahtarSatiri)
            {
                if (OgrenciNoKurali.OkunamayanHaneliMi(no))
                {
                    uyarilar.Add(new DosyaMesaji(ham.SatirNo,
                        $"Öğrenci numarasında okunamayan hane var ('{no}'); eşleştirme adımında benzer numara önerilir."));
                }
                else if (!OgrenciNoKurali.GecerliMi(no))
                {
                    uyarilar.Add(new DosyaMesaji(ham.SatirNo,
                        $"Öğrenci numarası geçersiz karakter içeriyor ('{no}'); eşleştirme adımında elle eşleştirilmesi gerekebilir."));
                }

                if (ilkGorulen.TryGetValue(no, out var ilkSatir))
                {
                    uyarilar.Add(new DosyaMesaji(ham.SatirNo, $"{no} numarası {ilkSatir}. satırda da var."));
                }
                else
                {
                    ilkGorulen[no] = ham.SatirNo;
                }
            }

            var adSoyad = AdSoyadKurali.Normallestir(ham.Ad);
            if (adSoyad.Length == 0 && !anahtarSatiri)
            {
                uyarilar.Add(new DosyaMesaji(ham.SatirNo, "Ad soyad boş."));
            }

            var kitapcik = ham.Kitapcik.Trim().ToUpperInvariant();
            if (kitapcik.Length == 0)
            {
                uyarilar.Add(new DosyaMesaji(ham.SatirNo, "Kitapçık türü boş."));
            }

            var tur = ham.Tur?.Trim();
            kayitlar.Add(new OptikKaydi(
                ham.SatirNo,
                no,
                numaraBos,
                adSoyad,
                kitapcik.Length == 0 ? null : kitapcik,
                string.IsNullOrEmpty(tur) ? null : tur,
                CevapKurali.Normallestir(ham.Cevap, soruSayisi)));
        }

        if (bosSayisi > 0)
        {
            uyarilar.Insert(0, new DosyaMesaji(null,
                $"{bosSayisi} adet numarası boş kayıt tespit edildi ve otomatik olarak tanımlandı."));
        }

        return new OptikOkumaSonucu(kodlama, soruSayisi, kayitlar, hatalar, uyarilar, hataliSatirlar);
    }

    /// <summary>Okunamayan satırdan numara (yalnızca geçerliyse) ve ad alınabildiği kadar alınır.</summary>
    private static HataliOptikSatiri HataliSatir(int satirNo, string satir, OptikFormatAyari ayar, string mesaj)
    {
        var no = OgrenciNoKurali.Normallestir(Alan(satir, ayar.OgrenciNo));
        var ad = AdSoyadKurali.Normallestir(Alan(satir, ayar.AdSoyad));
        return new HataliOptikSatiri(satirNo, OgrenciNoKurali.GecerliMi(no) ? no : null, ad.Length == 0 ? null : ad, mesaj);
    }

    /// <summary>Satır alanın sonuna ulaşmıyorsa eldeki kısmı döner (eksik kısım boş sayılır).</summary>
    private static string Alan(string satir, AlanAraligi aralik)
    {
        if (aralik.Baslangic >= satir.Length)
        {
            return string.Empty;
        }

        return satir.Substring(aralik.Baslangic, Math.Min(aralik.Uzunluk, satir.Length - aralik.Baslangic));
    }
}
