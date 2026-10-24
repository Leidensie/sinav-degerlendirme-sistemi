namespace Sds.Domain.Puanlama;

/// <summary>Ek not kaleminin türü (GEREKSINIMLER §7.4).</summary>
public enum EkNotTuru
{
    /// <summary>Değer doğrudan puana eklenir (Bonus +5, ceza −5).</summary>
    EkPuan = 1,

    /// <summary>0–100 arası not, ağırlığıyla sınav puanının yerine katılır (Proje %30).</summary>
    AgirlikliNot = 2,
}

/// <summary>Ek not kalemlerinin ad, ağırlık ve değer kuralları (karar verildi, GEREKSINIMLER §7.4).</summary>
public static class EkNotKurali
{
    public const int AdEnFazla = 40;
    public const decimal AgirlikliNotEnFazla = 100;
    public const decimal AgirlikToplamiEnFazla = 100;

    public static string AdDenetle(string? ad)
    {
        var temiz = string.Join(' ', (ad ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (temiz.Length == 0)
        {
            throw new IsKuraliHatasi("Kalem adı boş olamaz.");
        }

        if (temiz.Length > AdEnFazla)
        {
            throw new IsKuraliHatasi($"Kalem adı en fazla {AdEnFazla} karakter olabilir.");
        }

        return temiz;
    }

    /// <summary>Ağırlıklı kalemde %0'dan büyük, en fazla %100; ek puan kaleminde ağırlık olmaz.</summary>
    public static decimal? AgirlikDenetle(EkNotTuru tur, decimal? agirlik)
    {
        if (!Enum.IsDefined(tur))
        {
            throw new IsKuraliHatasi("Kalem türü geçersiz.");
        }

        if (tur == EkNotTuru.EkPuan)
        {
            return null;
        }

        if (agirlik is not { } a || a <= 0 || a > AgirlikToplamiEnFazla)
        {
            throw new IsKuraliHatasi("Ağırlıklı not kaleminin ağırlığı %0'dan büyük, en fazla %100 olmalıdır.");
        }

        return Math.Round(a, 2, MidpointRounding.AwayFromZero);
    }

    public static void AgirlikToplaminiDenetle(decimal toplam)
    {
        if (toplam > AgirlikToplamiEnFazla)
        {
            throw new IsKuraliHatasi($"Ağırlıklı kalemlerin toplamı %100'ü geçemez (şu an %{toplam:0.##}).");
        }
    }

    /// <summary>Ek puan −Maks ile +Maks arasında (negatif = ceza), ağırlıklı not 0–100 arasındadır.</summary>
    public static (decimal EnAz, decimal EnFazla) DegerAraligi(EkNotTuru tur, decimal maksPuan) =>
        tur == EkNotTuru.EkPuan ? (-maksPuan, maksPuan) : (0, AgirlikliNotEnFazla);

    public static decimal DegerDenetle(EkNotTuru tur, decimal maksPuan, decimal deger, string ogrenciNo)
    {
        var (enAz, enFazla) = DegerAraligi(tur, maksPuan);
        if (deger < enAz || deger > enFazla)
        {
            throw new IsKuraliHatasi($"{ogrenciNo} numaralı öğrencinin değeri ({deger:0.##}) {enAz:0.##} ile {enFazla:0.##} arasında olmalıdır.");
        }

        return Math.Round(deger, 2, MidpointRounding.AwayFromZero);
    }
}
