using Sds.Application.Ortak;
using Sds.Application.SinifListesi;
using Sds.Domain.Ogrenciler;

namespace Sds.Infrastructure.Dosyalar;

/// <summary>
/// OBİS sınıf listesi okuyucusu (GEREKSINIMLER §7.1): başlık satırı ilk 15 satırda aranır, ad ve soyad ayrıysa
/// birleştirilir, boş satırlar atlanır, numaralar metin olarak okunur.
/// </summary>
public class SinifListesiOkuyucu(BaslikEslemeAyari? ayar = null) : ISinifListesiOkuyucu
{
    private readonly BaslikEslemeAyari _ayar = ayar ?? BaslikEslemeAyari.Varsayilan;

    public async Task<SinifListesiOkumaSonucu> OkuAsync(Stream dosya, CancellationToken ct = default)
    {
        var kitap = await ExcelOkuma.AcAsync(dosya, ct);
        if (kitap is null)
        {
            return Hatali(ExcelOkuma.AcilamadiMesaji);
        }

        var baslik = ExcelOkuma.BaslikBul(kitap, _ayar.AranacakSatirSayisi, normal =>
        {
            var s = OgrenciSutunlari.Bul(normal, _ayar);
            return s.No is not null && s.AdVar;
        });
        if (baslik is null)
        {
            return Hatali(
                $"Başlık satırı bulunamadı: ilk {_ayar.AranacakSatirSayisi} satırda öğrenci numarası (\"Öğrenci No\", \"Numara\") " +
                "ve ad (\"Adı Soyadı\" ya da \"Adı\" + \"Soyadı\") sütunları olmalıdır.");
        }

        var sutunlar = OgrenciSutunlari.Bul(baslik.NormalBasliklar, _ayar);
        var ogrenciler = new List<SinifListesiOgrencisi>();
        var hatalar = new List<DosyaMesaji>();
        var uyarilar = new List<DosyaMesaji>();
        var ilkGorulen = new Dictionary<string, (int Satir, string AdSoyad)>();
        var cakisanlar = new HashSet<string>();

        for (var r = baslik.Satir + 1; r <= baslik.Sayfa.SonSatir; r++)
        {
            var no = sutunlar.NoOku(baslik.Sayfa, r);
            var adSoyad = sutunlar.AdOku(baslik.Sayfa, r);

            if (no.Length == 0)
            {
                if (adSoyad.Length > 0)
                {
                    hatalar.Add(new DosyaMesaji(r, $"Öğrenci numarası boş ({adSoyad})."));
                }

                continue;
            }

            if (!OgrenciNoKurali.GecerliMi(no))
            {
                hatalar.Add(new DosyaMesaji(r, $"Öğrenci numarası geçersiz ('{no}'); yalnızca rakam içermelidir."));
                continue;
            }

            if (ilkGorulen.TryGetValue(no, out var ilk))
            {
                if (TekrarDenetimi.Denetle(no, ilk.Satir, ilk.AdSoyad, r, adSoyad, cakisanlar) is { } hata)
                {
                    hatalar.Add(hata);
                }
                else
                {
                    uyarilar.Add(TekrarDenetimi.AyniKayitUyarisi(no, ilk.Satir, r));
                }

                continue;
            }

            ilkGorulen[no] = (r, adSoyad);
            if (adSoyad.Length == 0)
            {
                uyarilar.Add(new DosyaMesaji(r, $"{no} numaralı öğrencinin adı soyadı boş."));
            }

            ogrenciler.Add(new SinifListesiOgrencisi(r, no, adSoyad));
        }

        ogrenciler.RemoveAll(o => cakisanlar.Contains(o.OgrenciNo));
        if (ogrenciler.Count == 0 && hatalar.Count == 0)
        {
            hatalar.Add(new DosyaMesaji(null, "Listede öğrenci bulunamadı."));
        }

        return new SinifListesiOkumaSonucu(baslik.Sayfa.Ad, baslik.Satir, ogrenciler, hatalar, uyarilar);
    }

    private static SinifListesiOkumaSonucu Hatali(string mesaj) =>
        new(null, null, [], [new DosyaMesaji(null, mesaj)], []);
}
