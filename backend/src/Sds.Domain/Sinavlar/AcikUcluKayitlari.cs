using Sds.Domain.Puanlama;

namespace Sds.Domain.Sinavlar;

/// <summary>Açık uçlu puanın nereden geldiği.</summary>
public enum PuanKaynagi
{
    /// <summary>1. adımda yüklenen sınıf listesindeki puan sütunları.</summary>
    SinifListesi = 1,

    /// <summary>3. adımda yüklenen (doldurulmuş şablon ya da ayrı) puan dosyası.</summary>
    PuanDosyasi = 2,

    /// <summary>3. adımda tablodan elle.</summary>
    Elle = 3,
}

/// <summary>
/// Açık uçlu sınavın 3. adımındaki (Not Yükleme) taslak puan kaydı. Not düzenleme verileri gibi öğrenci numarasına bağlıdır:
/// sınıf listesi ya da soru yapısı değişse de silinmez; kaydı olmayan öğrenci "Girmedi" sayılır. Doğrulama (soru sayısı, tam puan,
/// maksimum) sınavın güncel yapısıyla adımın gösterilmesinde ve tamamlanmasında yapılır.
/// </summary>
public class SinavPuanKaydi
{
    public Guid SinavId { get; private set; }
    public string OgrenciNo { get; private set; } = string.Empty;

    /// <summary>S1..Sn (boş = <c>null</c>); listede soru sütunu yoksa <c>null</c>.</summary>
    public IReadOnlyList<decimal?>? SoruPuanlari { get; private set; }

    /// <summary>Dosyadaki SINAVNOTU ya da elle girilen toplam.</summary>
    public decimal? SinavNotu { get; private set; }

    public PuanKaynagi Kaynak { get; private set; }

    /// <summary>Dosyadan geldiyse dosyadaki satır numarası (mesajlarda gösterilir).</summary>
    public int? SatirNo { get; private set; }

    public Guid KullaniciId { get; private set; }
    public DateTimeOffset Tarih { get; private set; }

    public AcikUcluPuan Puan => new(SoruPuanlari, SinavNotu);

    private SinavPuanKaydi()
    {
    }

    internal SinavPuanKaydi(Guid sinavId, string ogrenciNo)
    {
        SinavId = sinavId;
        OgrenciNo = ogrenciNo;
    }

    internal void Yaz(AcikUcluPuan puan, PuanKaynagi kaynak, int? satirNo, Guid kullaniciId, DateTimeOffset zaman)
    {
        SoruPuanlari = puan.SoruPuanlari?.ToList();
        SinavNotu = puan.SinavNotu;
        Kaynak = kaynak;
        SatirNo = satirNo;
        KullaniciId = kullaniciId;
        Tarih = zaman;
    }
}

/// <summary>Açık uçlu puan girdisi (dosya satırı ya da elle).</summary>
/// <param name="SatirNo">Dosyadaki satır; elle girişte boş.</param>
public record PuanGirdisi(string OgrenciNo, AcikUcluPuan Puan, int? SatirNo = null);

/// <summary>3. adım tablosunun bir satırı (sınıf listesindeki her öğrenci için).</summary>
/// <param name="Kayit">Puan kaydı; yoksa öğrenci girmedi sayılır.</param>
/// <param name="HamPuan">Tam sayıya yuvarlanmış ham puan; girmediyse boş.</param>
/// <param name="Hatalar">Adımın tamamlanmasını engelleyen hatalar (satır numarası dahil).</param>
public record NotYuklemeSatiri(
    SinavListeOgrencisi Ogrenci, SinavPuanKaydi? Kayit, decimal? HamPuan, IReadOnlyList<string> Hatalar, IReadOnlyList<string> Uyarilar)
{
    public bool Girdi => HamPuan is not null;
}
