using Sds.Domain.Ogrenciler;
using Sds.Domain.Optik;

namespace Sds.Domain.Sinavlar;

/// <summary>
/// Sihirbazın 1. adımında yüklenen dosya ve okuma sonucu. Ham içerik ayrı tabloda (<see cref="SinavDosyaIcerigi"/>) saklanır;
/// böylece her sihirbaz işleminde megabaytlarca veri yüklenmez.
/// </summary>
public class SinavDosyasi
{
    public const int EnBuyukBoyut = 5 * 1024 * 1024;

    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }
    public DosyaTuru Tur { get; private set; }

    /// <summary>Sınıf listelerinde 1 ya da 2 (iki şube); optikte 1.</summary>
    public int Sira { get; private set; }

    public string DosyaAdi { get; private set; } = string.Empty;
    public long Boyut { get; private set; }
    public Guid YukleyenId { get; private set; }
    public DateTimeOffset YuklemeTarihi { get; private set; }

    /// <summary>Optik dosyasında algılanan karakter kodlaması.</summary>
    public string? Kodlama { get; private set; }

    public IReadOnlyList<DosyaMesaji> Hatalar { get; private set; } = [];
    public IReadOnlyList<DosyaMesaji> Uyarilar { get; private set; } = [];

    /// <summary>Optik dosyasında okunamayan satırlar (eşleştirme adımında da gösterilir).</summary>
    public IReadOnlyList<HataliOptikSatiri> HataliSatirlar { get; private set; } = [];

    private SinavDosyasi()
    {
    }

    public SinavDosyasi(
        Guid sinavId,
        DosyaTuru tur,
        int sira,
        string dosyaAdi,
        long boyut,
        Guid yukleyenId,
        DateTimeOffset zaman,
        IReadOnlyList<DosyaMesaji> hatalar,
        IReadOnlyList<DosyaMesaji> uyarilar,
        string? kodlama = null,
        IReadOnlyList<HataliOptikSatiri>? hataliSatirlar = null)
    {
        if (boyut > EnBuyukBoyut)
        {
            throw new IsKuraliHatasi($"Dosya en fazla {EnBuyukBoyut / 1024 / 1024} MB olabilir.");
        }

        Id = Guid.NewGuid();
        SinavId = sinavId;
        Tur = tur;
        Sira = sira;
        DosyaAdi = Path.GetFileName(dosyaAdi.Trim());
        Boyut = boyut;
        YukleyenId = yukleyenId;
        YuklemeTarihi = zaman;
        Hatalar = hatalar;
        Uyarilar = uyarilar;
        Kodlama = kodlama;
        HataliSatirlar = hataliSatirlar ?? [];
    }
}

/// <summary>Yüklenen dosyanın ham içeriği (arşiv ve gerekirse yeniden okuma için). Dosya silinince bu da silinir.</summary>
public class SinavDosyaIcerigi
{
    public Guid DosyaId { get; private set; }
    public byte[] Icerik { get; private set; } = [];

    private SinavDosyaIcerigi()
    {
    }

    public SinavDosyaIcerigi(Guid dosyaId, byte[] icerik)
    {
        DosyaId = dosyaId;
        Icerik = icerik;
    }
}

/// <summary>Optik dosyasının bir satırı ve eşleştirme adımındaki taslak kararı.</summary>
public class SinavOptikKaydi
{
    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }
    public int SatirNo { get; private set; }

    /// <summary>Numara boşsa geçici numara (<c>BOS-01</c>).</summary>
    public string OgrenciNo { get; private set; } = string.Empty;

    public bool NumaraBos { get; private set; }
    public string AdSoyad { get; private set; } = string.Empty;
    public string? Kitapcik { get; private set; }
    public string? SinavTuruKodu { get; private set; }

    /// <summary>Numarası anahtar numarası (<c>000000000</c>): cevap anahtarı satırıdır, öğrenci sayılmaz.</summary>
    public bool AnahtarSatiri => OgrenciNoKurali.AnahtarNumarasiMi(OgrenciNo);

    /// <summary>Soru sayısı uzunluğunda; A–E ya da boş için <c>-</c>.</summary>
    public string Cevaplar { get; private set; } = string.Empty;

    public Guid? EslesenListeOgrenciId { get; private set; }
    public EslesmeKaynagi? EslesmeKaynagi { get; private set; }
    public bool GozArdi { get; private set; }

    /// <summary>Kitapçık bilgisi boş ya da tanımsızsa hocanın eşleştirme adımında seçtiği kitapçık.</summary>
    public string? SeciliKitapcik { get; private set; }

    private SinavOptikKaydi()
    {
    }

    public SinavOptikKaydi(
        Guid sinavId, int satirNo, string ogrenciNo, bool numaraBos, string adSoyad, string? kitapcik, string? sinavTuruKodu, string cevaplar)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        SatirNo = satirNo;
        OgrenciNo = ogrenciNo;
        NumaraBos = numaraBos;
        AdSoyad = adSoyad;
        Kitapcik = kitapcik;
        SinavTuruKodu = sinavTuruKodu;
        Cevaplar = cevaplar;
    }

    internal void Eslestir(Guid listeOgrenciId, EslesmeKaynagi kaynak)
    {
        EslesenListeOgrenciId = listeOgrenciId;
        EslesmeKaynagi = kaynak;
    }

    internal void EslesmeyiCoz()
    {
        EslesenListeOgrenciId = null;
        EslesmeKaynagi = null;
    }

    internal void GozArdiAyarla(bool gozArdi) => GozArdi = gozArdi;

    internal void KitapcikSec(string? kitapcik) => SeciliKitapcik = kitapcik;

    internal void Temizle()
    {
        EslesmeyiCoz();
        GozArdi = false;
        SeciliKitapcik = null;
    }
}

/// <summary>Yüklenen sınıf listesindeki öğrenci (her dosyanın kendi satırları; birleştirme <see cref="Sinav.EtkinListe"/>'de).</summary>
public class SinavListeOgrencisi
{
    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }
    public int DosyaSira { get; private set; }
    public int SatirNo { get; private set; }
    public string OgrenciNo { get; private set; } = string.Empty;
    public string AdSoyad { get; private set; } = string.Empty;
    public bool GozArdi { get; private set; }

    private SinavListeOgrencisi()
    {
    }

    public SinavListeOgrencisi(Guid sinavId, int dosyaSira, int satirNo, string ogrenciNo, string adSoyad)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        DosyaSira = dosyaSira;
        SatirNo = satirNo;
        OgrenciNo = ogrenciNo;
        AdSoyad = adSoyad;
    }

    internal void GozArdiAyarla(bool gozArdi) => GozArdi = gozArdi;
}

/// <param name="DogruSiklar">Sıralı doğru şıklar (<c>"A"</c>, <c>"CD"</c>); girilmemişse boş.</param>
public record AnahtarSorusu(int SoruNo, string DogruSiklar, decimal Puan);

/// <summary>Bir kitapçığın cevap anahtarı.</summary>
public class KitapcikAnahtari
{
    public Guid SinavId { get; private set; }
    public string Kitapcik { get; private set; } = string.Empty;

    /// <summary>"Optikten seç" ile seçilen satır; bu satır öğrenci sayılmaz.</summary>
    public int? KaynakSatirNo { get; private set; }

    public IReadOnlyList<AnahtarSorusu> Sorular { get; private set; } = [];

    private KitapcikAnahtari()
    {
    }

    internal KitapcikAnahtari(Guid sinavId, string kitapcik)
    {
        SinavId = sinavId;
        Kitapcik = kitapcik;
    }

    internal void Guncelle(KitapcikGirdisi g)
    {
        KaynakSatirNo = g.KaynakSatirNo;
        Sorular = g.Cevaplar.Select((c, i) => new AnahtarSorusu(i + 1, c, g.Puanlar[i])).ToList();
    }

    internal void KaynagiKaldir() => KaynakSatirNo = null;

    public KitapcikGirdisi Girdi() =>
        new(Kitapcik, KaynakSatirNo, Sorular.Select(s => s.DogruSiklar).ToList(), Sorular.Select(s => s.Puan).ToList());
}

/// <summary>
/// Eşleştirme adımı tamamlanınca oluşan sınav öğrencisi. Sınıf listesinde olup optikte olmayan öğrenci
/// girmemiş sayılır ve puanı <see cref="GirmediPuani"/> olarak saklanır (GEREKSINIMLER §7.3). Ek notlar ve elle düzeltmeler
/// buraya değil öğrenci numarasına bağlıdır (<see cref="EkNotKalemi"/>, <see cref="ElleDuzeltme"/>).
/// </summary>
public class SinavOgrencisi
{
    public const decimal GirmediPuani = -1;

    public Guid Id { get; private set; }
    public Guid SinavId { get; private set; }
    public string OgrenciNo { get; private set; } = string.Empty;
    public string AdSoyad { get; private set; } = string.Empty;
    public OgrenciDurumu Durum { get; private set; }
    public int? OptikSatirNo { get; private set; }
    public string? Kitapcik { get; private set; }
    public string? Cevaplar { get; private set; }
    public EslesmeKaynagi? EslesmeKaynagi { get; private set; }

    /// <summary>
    /// Optikten hesaplanan, tam sayıya yuvarlanmış ham puan (<see cref="PuanYuvarlama"/>); girmeyenlerde <see cref="GirmediPuani"/>,
    /// göz ardı edilenlerde boş.
    /// </summary>
    public decimal? HamPuan { get; private set; }

    /// <summary>Açık uçlu sınavda soru bazlı puanlar a(i,s) (boş soru 0); yalnız toplam puan verildiyse ya da çoktan seçmelide boş.</summary>
    public IReadOnlyList<decimal>? SoruPuanlari { get; private set; }

    private SinavOgrencisi()
    {
    }

    /// <summary>Açık uçlu sınav öğrencisi: ham puanı varsa girdi, yoksa girmedi (<see cref="GirmediPuani"/>).</summary>
    internal static SinavOgrencisi AcikUclu(Guid sinavId, string ogrenciNo, string adSoyad, decimal? hamPuan, IReadOnlyList<decimal>? soruPuanlari)
    {
        var durum = hamPuan is null ? OgrenciDurumu.Girmedi : OgrenciDurumu.Girdi;
        return new SinavOgrencisi(sinavId, ogrenciNo, adSoyad, durum, null, null, hamPuan)
        {
            SoruPuanlari = durum == OgrenciDurumu.Girdi ? soruPuanlari?.ToList() : null,
        };
    }

    internal SinavOgrencisi(
        Guid sinavId, string ogrenciNo, string adSoyad, OgrenciDurumu durum, SinavOptikKaydi? optik, string? kitapcik, decimal? hamPuan)
    {
        Id = Guid.NewGuid();
        SinavId = sinavId;
        OgrenciNo = ogrenciNo;
        AdSoyad = adSoyad;
        Durum = durum;
        OptikSatirNo = optik?.SatirNo;
        Cevaplar = optik?.Cevaplar;
        EslesmeKaynagi = durum == OgrenciDurumu.Girdi ? optik?.EslesmeKaynagi : null;
        Kitapcik = kitapcik;
        HamPuan = durum switch
        {
            OgrenciDurumu.Girdi => hamPuan,
            OgrenciDurumu.Girmedi => GirmediPuani,
            _ => null,
        };
    }

    internal void HamPuanYaz(decimal hamPuan) => HamPuan = hamPuan;
}
