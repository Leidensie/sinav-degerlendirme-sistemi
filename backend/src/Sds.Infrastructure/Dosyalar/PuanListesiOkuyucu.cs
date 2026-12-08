using System.Text.RegularExpressions;
using Sds.Application.PuanListesi;
using Sds.Domain;
using Sds.Domain.Ogrenciler;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// Öğrenci no + değer listesi okuyucusu (GEREKSINIMLER §7.4, §7.6, §8, §10). Soru bazlı sütunlar varsa
/// puan = soru puanları toplamıdır; dosyadaki toplam uyuşmazsa uyarı verilir.
/// </summary>
public partial class PuanListesiOkuyucu : IPuanListesiOkuyucu
{
    [GeneratedRegex(@"^(?:S|SORU)?0*([1-9][0-9]*)$")]
    private static partial Regex SoruBasligi();

    public async Task<PuanListesiOkumaSonucu> OkuAsync(Stream dosya, PuanListesiSecenekleri secenekler, CancellationToken ct = default)
    {
        var kitap = await ExcelOkuma.AcAsync(dosya, ct);
        if (kitap is null)
        {
            return Hatali(ExcelOkuma.AcilamadiMesaji);
        }

        var ayar = secenekler.Basliklar;
        var baslik = ExcelOkuma.BaslikBul(kitap, ayar.AranacakSatirSayisi, normal =>
        {
            var s = OgrenciSutunlari.Bul(normal, ayar);
            return s.No is not null &&
                   (s.AdVar || secenekler.DegerSutunu is not null ||
                    ExcelOkuma.SutunBul(normal, secenekler.DegerBasliklari) is not null ||
                    normal.Values.Any(b => SoruBasligi().IsMatch(b) || secenekler.DegerBasligiIcerir.Any(b.Contains)));
        });
        if (baslik is null)
        {
            return Hatali(
                $"Başlık satırı bulunamadı: ilk {ayar.AranacakSatirSayisi} satırda öğrenci numarası (\"Öğrenci No\", \"OGRENCINO\") " +
                "ve değer sütunu olmalıdır.");
        }

        var hatalar = new List<DosyaMesaji>();
        var uyarilar = new List<DosyaMesaji>();
        var ogrenci = OgrenciSutunlari.Bul(baslik.NormalBasliklar, ayar);
        var dolu = ogrenci.Hepsi.ToHashSet();
        var sutunBilgileri = baslik.Basliklar.OrderBy(b => b.Key).Select(b => new SutunBilgisi(b.Key, b.Value)).ToList();

        var degerSutunu = secenekler.DegerSutunu;
        if (degerSutunu is { } secilen && !baslik.Basliklar.ContainsKey(secilen))
        {
            hatalar.Add(new DosyaMesaji(null, $"Seçilen sütun ({secilen}) başlık satırında yok."));
            degerSutunu = null;
        }

        var soruSutunlari = secenekler.SoruSutunlariniOku
            ? SoruSutunlariniBul(baslik, dolu, degerSutunu, hatalar)
            : [];
        dolu.UnionWith(soruSutunlari);

        if (degerSutunu is null && secenekler.DegerSutunu is null)
        {
            degerSutunu = DegerSutunuBul(baslik, secenekler, dolu, soruSutunlari.Count > 0, uyarilar);
        }

        var satirlar = new List<PuanSatiri>();
        var ilkGorulen = new Dictionary<string, PuanSatiri>();
        var cakisanlar = new HashSet<string>();
        for (var r = baslik.Satir + 1; r <= baslik.Sayfa.SonSatir; r++)
        {
            var no = ogrenci.NoOku(baslik.Sayfa, r);
            var adSoyad = ogrenci.AdOku(baslik.Sayfa, r);
            var satirHatalari = new List<string>();

            var dosyaDegeri = degerSutunu is { } d ? SayiOku(baslik.Sayfa, r, d, secenekler, satirHatalari) : null;
            var soruPuanlari = soruSutunlari
                .Select(c => SayiOku(baslik.Sayfa, r, c, secenekler with { EnFazla = null }, satirHatalari))
                .ToList();

            if (no.Length == 0)
            {
                var bosSatir = adSoyad.Length == 0 && satirHatalari.Count == 0 &&
                               dosyaDegeri is null && soruPuanlari.All(p => p is null);
                if (!bosSatir)
                {
                    hatalar.Add(new DosyaMesaji(r, "Öğrenci numarası boş."));
                }

                continue;
            }

            if (!OgrenciNoKurali.GecerliMi(no))
            {
                satirHatalari.Insert(0, $"Öğrenci numarası geçersiz ('{no}'); yalnızca rakam içermelidir.");
            }

            if (satirHatalari.Count > 0)
            {
                hatalar.AddRange(satirHatalari.Select(m => new DosyaMesaji(r, m)));
                continue;
            }

            var puan = dosyaDegeri;
            if (soruPuanlari.Any(p => p is not null))
            {
                puan = soruPuanlari.Sum(p => p ?? 0);
                if (dosyaDegeri is { } toplam && toplam != puan)
                {
                    uyarilar.Add(new DosyaMesaji(r,
                        $"Dosyadaki toplam ({ExcelOkuma.SayiYaz(toplam)}) soru puanlarının toplamıyla " +
                        $"({ExcelOkuma.SayiYaz(puan.Value)}) uyuşmuyor; soru puanlarının toplamı kullanıldı."));
                }
            }

            var yeni = new PuanSatiri(r, no, adSoyad, puan, soruPuanlari, dosyaDegeri);
            if (ilkGorulen.TryGetValue(no, out var ilk))
            {
                if (TekrarDenetimi.Denetle(no, ilk.SatirNo, ilk.AdSoyad, r, adSoyad, cakisanlar) is { } hata)
                {
                    hatalar.Add(hata);
                }
                else if (ilk.Puan != yeni.Puan || !ilk.SoruPuanlari.SequenceEqual(yeni.SoruPuanlari))
                {
                    // Aynı öğrenci ama hangi değerin geçerli olduğu bilinemez: tek kayıt sayılamaz.
                    cakisanlar.Add(no);
                    hatalar.Add(new DosyaMesaji(r,
                        $"{no} numarası {ilk.SatirNo}. satırda farklı değerle de var. Bu numaralı kayıtlar alınmadı."));
                }
                else
                {
                    uyarilar.Add(TekrarDenetimi.AyniKayitUyarisi(no, ilk.SatirNo, r));
                }

                continue;
            }

            ilkGorulen[no] = yeni;
            satirlar.Add(yeni);
        }

        satirlar.RemoveAll(s => cakisanlar.Contains(s.OgrenciNo));

        return new PuanListesiOkumaSonucu(
            baslik.Sayfa.Ad, baslik.Satir, sutunBilgileri, degerSutunu, soruSutunlari.Count, satirlar, hatalar, uyarilar);
    }

    /// <summary>S1..Sn sütunlarını soru sırasına göre döner. Numaralar 1'den kesintisiz değilse hata verir ve hiçbirini almaz.</summary>
    private static List<int> SoruSutunlariniBul(BaslikSatiri baslik, HashSet<int> dolu, int? degerSutunu, List<DosyaMesaji> hatalar)
    {
        var bulunan = baslik.NormalBasliklar
            .Where(b => !dolu.Contains(b.Key) && b.Key != degerSutunu)
            .Select(b => (Sutun: b.Key, Eslesme: SoruBasligi().Match(b.Value)))
            .Where(x => x.Eslesme.Success)
            .Select(x => (x.Sutun, SoruNo: int.Parse(x.Eslesme.Groups[1].Value)))
            .OrderBy(x => x.SoruNo)
            .ToList();

        if (bulunan.Count == 0)
        {
            return [];
        }

        if (!bulunan.Select(x => x.SoruNo).SequenceEqual(Enumerable.Range(1, bulunan.Count)))
        {
            var adlar = string.Join(", ", bulunan.OrderBy(x => x.Sutun).Select(x => baslik.Basliklar[x.Sutun]));
            hatalar.Add(new DosyaMesaji(null,
                $"Soru sütunları 1'den başlayıp kesintisiz numaralanmalıdır (bulunan: {adlar}). Soru bazlı puanlar okunmadı."));
            return [];
        }

        return bulunan.Select(x => x.Sutun).ToList();
    }

    private static int? DegerSutunuBul(
        BaslikSatiri baslik, PuanListesiSecenekleri secenekler, HashSet<int> dolu, bool soruVar, List<DosyaMesaji> uyarilar)
    {
        var adaylar = baslik.NormalBasliklar.Where(b => !dolu.Contains(b.Key)).ToDictionary();
        if (ExcelOkuma.SutunBul(adaylar, secenekler.DegerBasliklari) is { } tam)
        {
            return tam;
        }

        var icerenler = adaylar
            .Where(b => secenekler.DegerBasligiIcerir.Any(b.Value.Contains))
            .Select(b => b.Key)
            .Order()
            .ToList();
        if (icerenler.Count == 1)
        {
            return icerenler[0];
        }

        if (icerenler.Count > 1)
        {
            var adlar = string.Join(", ", icerenler.Select(c => $"'{baslik.Basliklar[c]}'"));
            uyarilar.Add(new DosyaMesaji(null, $"Değer sütunu belirlenemedi, birden fazla aday var: {adlar}. Lütfen sütun seçin."));
        }
        else if (!soruVar)
        {
            uyarilar.Add(new DosyaMesaji(null,
                $"Değer sütunu bulunamadı (başlıkta {string.Join(", ", secenekler.DegerBasligiIcerir)} geçmeli). Lütfen sütun seçin."));
        }

        return null;
    }

    private static decimal? SayiOku(TabloSayfasi sayfa, int satir, int sutun, PuanListesiSecenekleri secenekler, List<string> hatalar)
    {
        var hucre = sayfa[satir, sutun];
        var harf = ExcelOkuma.SutunHarfi(sutun);
        if (!ExcelOkuma.SayiOku(hucre, out var sayi))
        {
            hatalar.Add($"{harf} sütunundaki '{ExcelOkuma.Metin(hucre).Trim()}' geçerli bir sayı değil.");
            return null;
        }

        if (sayi < secenekler.EnAz || sayi > secenekler.EnFazla)
        {
            var aralik = secenekler.EnFazla is { } enFazla
                ? $"{ExcelOkuma.SayiYaz(secenekler.EnAz)}–{ExcelOkuma.SayiYaz(enFazla)} aralığında"
                : $"en az {ExcelOkuma.SayiYaz(secenekler.EnAz)}";
            hatalar.Add($"{harf} sütunundaki değer ({ExcelOkuma.SayiYaz(sayi.Value)}) {aralik} olmalıdır.");
            return null;
        }

        return sayi;
    }

    private static PuanListesiOkumaSonucu Hatali(string mesaj) =>
        new(null, null, [], null, 0, [], [new DosyaMesaji(null, mesaj)], []);
}
