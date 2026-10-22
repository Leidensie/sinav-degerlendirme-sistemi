namespace Sds.Domain.Kullanicilar;

/// <param name="MaksHataliDeneme">Bu kadar art arda hatalı denemeden sonra kilitlenir.</param>
/// <param name="KilitSuresi">Kilidin süresi.</param>
public record GirisKilidiKurali(int MaksHataliDeneme, TimeSpan KilitSuresi)
{
    public static readonly GirisKilidiKurali Varsayilan = new(5, TimeSpan.FromMinutes(5));
}

/// <summary>
/// Bir e-posta için art arda hatalı giriş sayacı. Hesabın var olup olmamasından bağımsız tutulur
/// (kilit davranışı, e-postanın kayıtlı olup olmadığını belli etmesin diye).
/// Başarılı girişte kayıt silinir; kilit süresi dolunca sayaç sıfırdan başlar.
/// </summary>
public class GirisDenemesi
{
    public string Eposta { get; private set; } = string.Empty;
    public int HataliSayisi { get; private set; }
    public DateTimeOffset? KilitBitis { get; private set; }

    private GirisDenemesi()
    {
    }

    public GirisDenemesi(string eposta)
    {
        Eposta = eposta;
    }

    public bool KilitliMi(DateTimeOffset simdi) => KilitBitis > simdi;

    public TimeSpan KalanKilitSuresi(DateTimeOffset simdi) =>
        KilitliMi(simdi) ? KilitBitis!.Value - simdi : TimeSpan.Zero;

    public int KalanHak(GirisKilidiKurali kural) => Math.Max(0, kural.MaksHataliDeneme - HataliSayisi);

    public void HataliDenemeKaydet(DateTimeOffset simdi, GirisKilidiKurali kural)
    {
        if (KilitliMi(simdi))
        {
            return;
        }

        if (KilitBitis is not null)
        {
            // Önceki kilit dolmuş: yeni bir tur başlar.
            KilitBitis = null;
            HataliSayisi = 0;
        }

        HataliSayisi++;
        if (HataliSayisi >= kural.MaksHataliDeneme)
        {
            KilitBitis = simdi + kural.KilitSuresi;
        }
    }
}
