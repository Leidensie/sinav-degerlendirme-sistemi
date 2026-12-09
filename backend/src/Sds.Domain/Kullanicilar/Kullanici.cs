namespace Sds.Domain.Kullanicilar;

public class Kullanici
{
    public Guid Id { get; private set; }
    public string AdSoyad { get; private set; } = string.Empty;
    public string Eposta { get; private set; } = string.Empty;
    public string PersonelNo { get; private set; } = string.Empty;
    public string? Unvan { get; private set; }
    public string SifreHash { get; private set; } = string.Empty;
    public Rol Roller { get; private set; }

    /// <summary>İlk girişte ve şifre sıfırlandıktan sonra true: kullanıcı şifresini değiştirmeden sisteme giremez.</summary>
    public bool MustChangePassword { get; private set; }

    public bool Aktif { get; private set; }

    /// <summary>
    /// Token'lara yazılır ve her istekte karşılaştırılır. Şifre değişince, sıfırlanınca ya da hesap
    /// pasifleşince yenilenir; böylece önceden verilmiş tüm token'lar geçersiz olur.
    /// </summary>
    public string GuvenlikDamgasi { get; private set; } = string.Empty;

    private Kullanici()
    {
    }

    public Kullanici(string adSoyad, string eposta, string personelNo, string? unvan, Rol roller, string sifreHash, bool sifreDegistirmeli = true)
    {
        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            throw new IsKuraliHatasi("Ad soyad boş olamaz.");
        }

        if (string.IsNullOrWhiteSpace(personelNo))
        {
            throw new IsKuraliHatasi("Personel numarası boş olamaz.");
        }

        if (roller == Rol.Yok)
        {
            throw new IsKuraliHatasi("Kullanıcının en az bir rolü olmalıdır.");
        }

        Id = Guid.NewGuid();
        AdSoyad = adSoyad.Trim();
        Eposta = EpostaKurali.Normallestir(eposta);
        PersonelNo = personelNo.Trim();
        Unvan = string.IsNullOrWhiteSpace(unvan) ? null : unvan.Trim();
        Roller = roller;
        SifreHash = sifreHash;
        MustChangePassword = sifreDegistirmeli;
        Aktif = true;
        DamgayiYenile();
    }

    public bool RoluVar(Rol rol) => (Roller & rol) == rol;

    /// <summary>Kullanıcı kendi şifresini değiştirdi; zorunlu değiştirme bayrağı kalkar.</summary>
    public void SifreyiDegistir(string yeniSifreHash)
    {
        SifreHash = yeniSifreHash;
        MustChangePassword = false;
        DamgayiYenile();
    }

    /// <summary>Yönetici şifreyi sıfırladı; kullanıcı ilk girişte yeniden değiştirmek zorundadır.</summary>
    public void SifreyiSifirla(string yeniSifreHash)
    {
        SifreHash = yeniSifreHash;
        MustChangePassword = true;
        DamgayiYenile();
    }

    /// <summary>Yönetici rolleri değiştirdi; rol token'a yazıldığı için damga yenilenir (kullanıcı yeniden giriş yapar).</summary>
    public void RolleriDegistir(Rol yeni)
    {
        if (yeni == Rol.Yok)
        {
            throw new IsKuraliHatasi("Kullanıcının en az bir rolü olmalıdır.");
        }

        if (yeni == Roller)
        {
            return;
        }

        Roller = yeni;
        DamgayiYenile();
    }

    public void Pasiflestir()
    {
        Aktif = false;
        DamgayiYenile();
    }

    public void Aktiflestir() => Aktif = true;

    private void DamgayiYenile() => GuvenlikDamgasi = Guid.NewGuid().ToString("N");
}
