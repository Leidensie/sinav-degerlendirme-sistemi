using Sds.Domain.Puanlama;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Sınava eklenen adlı not kalemi (Proje, Sunum, Bonus...; GEREKSINIMLER §7.4). Tabloda ayrı sütundur.
/// Değerler öğrenci numarasına bağlıdır; böylece eşleştirme adımı yeniden kaydedilip sınav öğrencileri baştan oluşsa da korunur.
/// </summary>
public class EkNotKalemi
{
    private readonly List<OgrenciEkNot> _degerler = [];

    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }
    public string Ad { get; private set; } = string.Empty;
    public EkNotTuru Tur { get; private set; }

    /// <summary>Ağırlıklı notta yüzde (30 = %30); ek puanda boş.</summary>
    public decimal? Agirlik { get; private set; }

    /// <summary>Tablodaki sütun sırası.</summary>
    public int Sira { get; private set; }

    public Guid OlusturanId { get; private set; }
    public DateTimeOffset OlusturmaTarihi { get; private set; }

    public IReadOnlyCollection<OgrenciEkNot> Degerler => _degerler;

    private EkNotKalemi()
    {
    }

    internal EkNotKalemi(Guid sinavId, string ad, EkNotTuru tur, decimal? agirlik, int sira, Guid olusturanId, DateTimeOffset zaman)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        Ad = ad;
        Tur = tur;
        Agirlik = agirlik;
        Sira = sira;
        OlusturanId = olusturanId;
        OlusturmaTarihi = zaman;
    }

    public decimal? Deger(string ogrenciNo) => _degerler.FirstOrDefault(d => d.OgrenciNo == ogrenciNo)?.Deger;

    internal void Guncelle(string ad, EkNotTuru tur, decimal? agirlik)
    {
        Ad = ad;
        Tur = tur;
        Agirlik = agirlik;
    }

    /// <summary>Değeri yazar; <c>null</c> değeri siler. Değer değişmediyse kaydı (kim, ne zaman) değiştirmez.</summary>
    internal void DegerYaz(string ogrenciNo, decimal? deger, Guid kullaniciId, DateTimeOffset zaman)
    {
        var mevcut = _degerler.FirstOrDefault(d => d.OgrenciNo == ogrenciNo);
        if (deger is not { } yeni)
        {
            if (mevcut is not null)
            {
                _degerler.Remove(mevcut);
            }

            return;
        }

        if (mevcut is null)
        {
            _degerler.Add(new OgrenciEkNot(Id, ogrenciNo, yeni, kullaniciId, zaman));
        }
        else if (mevcut.Deger != yeni)
        {
            mevcut.Guncelle(yeni, kullaniciId, zaman);
        }
    }
}

/// <summary>Bir öğrencinin bir kalemdeki değeri ve onu kimin ne zaman girdiği.</summary>
public class OgrenciEkNot
{
    public Guid KalemId { get; private set; }
    public string OgrenciNo { get; private set; } = string.Empty;
    public decimal Deger { get; private set; }
    public Guid KullaniciId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    private OgrenciEkNot()
    {
    }

    internal OgrenciEkNot(Guid kalemId, string ogrenciNo, decimal deger, Guid kullaniciId, DateTimeOffset zaman)
    {
        KalemId = kalemId;
        OgrenciNo = ogrenciNo;
        Deger = deger;
        KullaniciId = kullaniciId;
        Tarih = zaman;
    }

    internal void Guncelle(decimal deger, Guid kullaniciId, DateTimeOffset zaman)
    {
        Deger = deger;
        KullaniciId = kullaniciId;
        Tarih = zaman;
    }
}

/// <summary>Elle düzeltilen puan alanı (GEREKSINIMLER §7.4).</summary>
public enum PuanAlani
{
    /// <summary>Kalemler elle girilen ham puana uygulanır.</summary>
    HamPuan = 1,

    /// <summary>Doğrudan son puan olur; kalemler uygulanmaz.</summary>
    DuzeltilmisPuan = 2,
}

/// <summary>
/// Elle düzeltme geçmişinin bir kaydı (kim, ne zaman, eski/yeni, açıklama). Öğrenci numarasına bağlıdır; bir öğrencinin bir alandaki
/// geçerli düzeltmesi o alandaki son kayıttır (<see cref="YeniPuan"/> boşsa düzeltme kaldırılmıştır).
/// </summary>
public class ElleDuzeltme
{
    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }

    /// <summary>Sınav içinde artan sıra; geçmiş bu sırayla okunur.</summary>
    public int Sira { get; private set; }

    public string OgrenciNo { get; private set; } = string.Empty;
    public PuanAlani Alan { get; private set; }

    /// <summary>Değişiklikten önce o alanda geçerli olan puan (önceki düzeltme ya da hesaplanan).</summary>
    public decimal? EskiPuan { get; private set; }

    /// <summary>Boşsa düzeltme kaldırıldı, hesaplanan puana dönüldü.</summary>
    public decimal? YeniPuan { get; private set; }

    /// <summary>Düzeltme anında sistemin hesapladığı puan; sonradan değişirse tabloda belirtilir.</summary>
    public decimal? HesaplananPuan { get; private set; }

    public string? Aciklama { get; private set; }

    /// <summary>
    /// Puan, öğrenci "Girmedi" görünürken girildi (optik kağıdı okunamadı / kayboldu): öğrenci sınava girmiş sayılır.
    /// Öğrenci girmişken yapılan düzeltme, sonradan girmedi olursa uygulanmaz.
    /// </summary>
    public bool GirmeyeneGirildi { get; private set; }

    public Guid KullaniciId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    private ElleDuzeltme()
    {
    }

    internal ElleDuzeltme(
        Guid sinavId, int sira, string ogrenciNo, PuanAlani alan, decimal? eskiPuan, decimal? yeniPuan, decimal? hesaplananPuan,
        string? aciklama, bool girmeyeneGirildi, Guid kullaniciId, DateTimeOffset zaman)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        Sira = sira;
        GirmeyeneGirildi = girmeyeneGirildi;
        OgrenciNo = ogrenciNo;
        Alan = alan;
        EskiPuan = eskiPuan;
        YeniPuan = yeniPuan;
        HesaplananPuan = hesaplananPuan;
        Aciklama = aciklama;
        KullaniciId = kullaniciId;
        Tarih = zaman;
    }
}

/// <summary>
/// Not düzenleme tablosunun bir satırı (girmeyenlerde puanlar <see cref="SinavOgrencisi.GirmediPuani"/>). Sınava girip girmediği
/// <see cref="Girdi"/>'dir, <see cref="SinavOgrencisi.Durum"/> değil: "Girmedi" öğrenciye elle puan girildiyse girmiş sayılır.
/// </summary>
/// <param name="HesaplananHam">Optikten hesaplanan, tam sayıya yuvarlanmış ham puan.</param>
/// <param name="HamPuan">Tabloda görünen ham puan: elle girilmişse o, değilse hesaplanan.</param>
/// <param name="Kalemler">Kalem kimliği → öğrencinin değeri (girilmemişse boş).</param>
/// <param name="HesaplananDuzeltilmis">Kalemler uygulanmış puan (elle düzeltilmiş puan hariç).</param>
/// <param name="DuzeltilmisPuan">Son puan: elle düzeltilmişse o, değilse hesaplanan.</param>
/// <param name="HamDegisti">Elle ham puan girildikten sonra hesaplanan ham puan değişti (örn. anahtar düzeltildi).</param>
/// <param name="ElleGirdi">Optik kaydı yok ("Girmedi") ama elle puan girildi; sınava girmiş sayılır.</param>
public record NotSatiri(
    SinavOgrencisi Ogrenci,
    decimal HesaplananHam,
    decimal HamPuan,
    IReadOnlyDictionary<Guid, decimal?> Kalemler,
    decimal HesaplananDuzeltilmis,
    decimal DuzeltilmisPuan,
    ElleDuzeltme? HamDuzeltmesi,
    ElleDuzeltme? DuzeltilmisDuzeltmesi,
    bool HamDegisti,
    bool DuzeltilmisDegisti,
    bool ElleGirdi = false)
{
    public bool Girdi => Ogrenci.Durum == OgrenciDurumu.Girdi || ElleGirdi;
}
