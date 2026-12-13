using Sds.Domain;
using Sds.Domain.Kullanicilar;

namespace Sds.Api.Tohumlama;

/// <summary>Temiz kurulumdaki bir başlangıç hesabı. Şifre geçicidir, ilk girişte değiştirilir.</summary>
public sealed record BaslangicHesabi(string AdSoyad, string Eposta, string PersonelNo, Rol Roller, string Sifre);

/// <summary>
/// Temiz kurulumun (GEREKSINIMLER-v2 §10) başlangıç hesapları: 1 Dekanlık ve Bilgisayar Mühendisliği'nin bölüm başkanı.
/// E-posta ve geçici şifre yalnız ortam değişkenlerinden okunur (koda ve depoya girmez):
/// <c>Tohumlama__DekanlikEposta</c>, <c>Tohumlama__DekanlikSifre</c>, <c>Tohumlama__BolumBaskaniEposta</c>, <c>Tohumlama__BolumBaskaniSifre</c>.
/// Ad soyad ve personel numarası isteğe bağlıdır (<c>...AdSoyad</c>, <c>...PersonelNo</c>); hesap açıldıktan sonra değiştirilebilir.
/// </summary>
public static class BaslangicHesaplari
{
    /// <summary>Elle verilen geçici şifrenin en az uzunluğu (rastgele üretilen geçici şifreler 14 karakterdir).</summary>
    public const int SifreEnAzUzunluk = 12;

    private static readonly (string Onek, string Etiket, string VarsayilanAd, string VarsayilanPersonelNo, Rol Roller)[] Tanimlar =
    [
        ("Dekanlik", "Dekanlık", "Dekanlık", "00001", Rol.Dekanlik),
        ("BolumBaskani", "Bölüm başkanı", "Bölüm Başkanı", "00002", Rol.BolumBaskani),
    ];

    /// <summary>Ayarları okur ve denetler. Eksik ya da hatalı her değer tek mesajda listelenir.</summary>
    /// <exception cref="InvalidOperationException">Bir değer eksik ya da kurala uymuyorsa.</exception>
    public static IReadOnlyList<BaslangicHesabi> Oku(IConfiguration ayarlar)
    {
        var bolum = ayarlar.GetSection("Tohumlama");
        var hatalar = new List<string>();
        var hesaplar = new List<BaslangicHesabi>();

        foreach (var t in Tanimlar)
        {
            var eposta = bolum[$"{t.Onek}Eposta"]?.Trim();
            var sifre = bolum[$"{t.Onek}Sifre"];
            var adSoyad = Bos(bolum[$"{t.Onek}AdSoyad"]) ?? t.VarsayilanAd;
            var personelNo = Bos(bolum[$"{t.Onek}PersonelNo"]) ?? t.VarsayilanPersonelNo;

            if (string.IsNullOrEmpty(eposta))
            {
                hatalar.Add($"Tohumlama__{t.Onek}Eposta tanımlı değil.");
            }
            else
            {
                try
                {
                    eposta = EpostaKurali.Normallestir(eposta);
                }
                catch (IsKuraliHatasi)
                {
                    hatalar.Add($"Tohumlama__{t.Onek}Eposta geçerli bir e-posta adresi değil.");
                }
            }

            if (string.IsNullOrEmpty(sifre))
            {
                hatalar.Add($"Tohumlama__{t.Onek}Sifre tanımlı değil.");
            }
            else
            {
                // Uzunluk burada daha sıkı (12); genel kuraldan yalnız harf/rakam denetimleri alınır.
                var kural = new List<string>();
                if (sifre.Length < SifreEnAzUzunluk)
                {
                    kural.Add($"Şifre en az {SifreEnAzUzunluk} karakter olmalıdır.");
                }

                kural.AddRange(SifreKurali.Dogrula(sifre.PadRight(SifreKurali.EnAzUzunluk, '_')));
                hatalar.AddRange(kural.Select(k => $"Tohumlama__{t.Onek}Sifre: {k}"));
            }

            hesaplar.Add(new BaslangicHesabi(adSoyad, eposta ?? string.Empty, personelNo, t.Roller, sifre ?? string.Empty));
        }

        if (hatalar.Count == 0 && hesaplar[0].Eposta == hesaplar[1].Eposta)
        {
            hatalar.Add("Dekanlık ve bölüm başkanı için farklı e-posta adresleri verilmelidir.");
        }

        if (hatalar.Count > 0)
        {
            throw new InvalidOperationException(
                "Temiz kurulum için başlangıç hesapları okunamadı (Tohumlama__DemoVeri kapalı ve veritabanında kullanıcı yok):"
                + Environment.NewLine + string.Join(Environment.NewLine, hatalar.Select(h => "  - " + h)));
        }

        return hesaplar;
    }

    private static string? Bos(string? deger) => string.IsNullOrWhiteSpace(deger) ? null : deger.Trim();
}
