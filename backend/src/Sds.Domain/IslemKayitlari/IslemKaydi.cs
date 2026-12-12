namespace Sds.Domain.IslemKayitlari;

/// <summary>İşlem kaydının türü (GEREKSINIMLER-v2 §3). Sayısal değerler veritabanında saklanır; sona ekleyin, sırayı değiştirmeyin.</summary>
public enum IslemTuru
{
    Giris = 1,
    Cikis = 2,
    SifreDegistirme = 3,
    SifreTalebi = 4,
    SifreSifirlama = 5,
    KullaniciIslemi = 6,
    RolAtama = 7,
    YardimciAtama = 8,
    EgitmenAtama = 9,
    BolumIslemi = 10,
    DonemIslemi = 11,
    DersIslemi = 12,
    SinavOlusturma = 13,
    SinavSilme = 14,
    SinavGirisi = 15,
    CevapAnahtari = 16,
    Eslestirme = 17,
    NotDegisikligi = 18,
    EkNot = 19,
    OgrenmeCiktisi = 20,
    AdimTamamlama = 21,
    RaporGonderme = 22,
    RaporRevizyon = 23,
    AyarDegisikligi = 24,
    YapayZeka = 25,
    DersAktarimi = 26,
}

/// <summary>
/// Kim, hangi rolle, ne zaman, neyi yaptı (GEREKSINIMLER-v2 §3). Kayıt değiştirilmez ve silinmez. Ad, rol ve ders etiketi o anki
/// hâliyle kopyalanır (kullanıcı ya da ders sonradan değişse de kayıt aynı kalır). Yardımcının işlemi kendi kimliğiyle yazılır.
/// </summary>
public class IslemKaydi
{
    public const int AciklamaEnUzun = 500;
    public const int AyrintiEnUzun = 8000;

    public Guid Id { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    /// <summary>Başarısız giriş gibi kimliği belli olmayan işlemlerde boş.</summary>
    public Guid? KullaniciId { get; private set; }

    public string KullaniciAdi { get; private set; } = string.Empty;

    /// <summary>İşlemin yapıldığı roldeki ad: "Dekanlık", "Bölüm Başkanı", "Öğretim Elemanı", "Yardımcı Öğretim Elemanı".</summary>
    public string Rol { get; private set; } = string.Empty;

    public IslemTuru Tur { get; private set; }

    /// <summary>Kaydın görünürlüğü için: işlemin ait olduğu bölüm (Dekanlık işlemlerinde boş olabilir).</summary>
    public Guid? BolumId { get; private set; }

    public Guid? DersId { get; private set; }

    /// <summary>"BIL301 – Veri Yapıları (2026-2027 Güz)".</summary>
    public string? DersEtiketi { get; private set; }

    /// <summary>"Vize", "Final", "Bütünleme".</summary>
    public string? Sinav { get; private set; }

    public string Aciklama { get; private set; } = string.Empty;

    /// <summary>İsteğe bağlı JSON (istek içeriği ya da önce/sonra); şifre içermez.</summary>
    public string? Ayrinti { get; private set; }

    private IslemKaydi()
    {
    }

    public IslemKaydi(
        DateTimeOffset tarih,
        Guid? kullaniciId,
        string kullaniciAdi,
        string rol,
        IslemTuru tur,
        string aciklama,
        Guid? bolumId = null,
        Guid? dersId = null,
        string? dersEtiketi = null,
        string? sinav = null,
        string? ayrinti = null)
    {
        if (string.IsNullOrWhiteSpace(aciklama))
        {
            throw new ArgumentException("İşlem açıklaması boş olamaz.", nameof(aciklama));
        }

        Id = Guid.NewGuid();
        Tarih = tarih;
        KullaniciId = kullaniciId;
        KullaniciAdi = kullaniciAdi.Trim();
        Rol = rol;
        Tur = tur;
        Aciklama = Kisalt(aciklama.Trim(), AciklamaEnUzun)!;
        BolumId = bolumId;
        DersId = dersId;
        DersEtiketi = dersEtiketi;
        Sinav = sinav;
        Ayrinti = Kisalt(ayrinti, AyrintiEnUzun);
    }

    /// <summary>Uzun metni sınırda keser ve sonuna "…" koyar.</summary>
    public static string? Kisalt(string? metin, int enUzun) =>
        metin is null || metin.Length <= enUzun ? metin : string.Concat(metin.AsSpan(0, enUzun - 1), "…");

    public static string TurAdi(IslemTuru tur) => tur switch
    {
        IslemTuru.Giris => "Giriş",
        IslemTuru.Cikis => "Çıkış",
        IslemTuru.SifreDegistirme => "Şifre değiştirme",
        IslemTuru.SifreTalebi => "Şifre talebi",
        IslemTuru.SifreSifirlama => "Şifre sıfırlama",
        IslemTuru.KullaniciIslemi => "Kullanıcı işlemi",
        IslemTuru.RolAtama => "Rol atama",
        IslemTuru.YardimciAtama => "Yardımcı atama",
        IslemTuru.EgitmenAtama => "Eğitmen atama",
        IslemTuru.BolumIslemi => "Bölüm işlemi",
        IslemTuru.DonemIslemi => "Dönem işlemi",
        IslemTuru.DersIslemi => "Ders işlemi",
        IslemTuru.SinavOlusturma => "Sınav oluşturma",
        IslemTuru.SinavSilme => "Sınav silme",
        IslemTuru.SinavGirisi => "Sınav girişi",
        IslemTuru.CevapAnahtari => "Cevap anahtarı",
        IslemTuru.Eslestirme => "Eşleştirme",
        IslemTuru.NotDegisikligi => "Not değişikliği",
        IslemTuru.EkNot => "Ek not",
        IslemTuru.OgrenmeCiktisi => "Öğrenme çıktısı",
        IslemTuru.AdimTamamlama => "Adım tamamlama",
        IslemTuru.RaporGonderme => "Rapor gönderme",
        IslemTuru.RaporRevizyon => "Rapor revizyonu",
        IslemTuru.AyarDegisikligi => "Ayar değişikliği",
        IslemTuru.YapayZeka => "Yapay zeka",
        IslemTuru.DersAktarimi => "Ders aktarımı",
        _ => tur.ToString(),
    };
}
