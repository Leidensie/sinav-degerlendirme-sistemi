using Sds.Domain;
using Sds.Domain.Ogrenciler;
using Sds.Domain.Optik;

namespace Sds.Application.Optik;

/// <summary>
/// Optik dosyasındaki bir satır. Cevap anahtarı satırı da burada bir kayıttır: numarası <c>000000000</c> olanlar
/// (<see cref="AnahtarSatiri"/>) öğrenci sayılmaz ve 2. adımda kitapçıklarına göre önerilir; hoca başka satır da seçebilir.
/// </summary>
/// <param name="SatirNo">Dosyadaki 1 tabanlı satır numarası.</param>
/// <param name="OgrenciNo">Numara boşsa geçici numara (<c>BOS-01</c> ...).</param>
/// <param name="Kitapcik">Büyük harf; boşsa <c>null</c>.</param>
/// <param name="Cevaplar">Soru sayısı uzunluğunda; A–E ya da boş için <c>-</c>.</param>
public record OptikKaydi(
    int SatirNo,
    string OgrenciNo,
    bool NumaraBos,
    string AdSoyad,
    string? Kitapcik,
    string? SinavTuru,
    string Cevaplar)
{
    public bool AnahtarSatiri => OgrenciNoKurali.AnahtarNumarasiMi(OgrenciNo);
}

/// <param name="Kodlama">Algılanan karakter kodlaması (örn. "UTF-8", "Windows-1254").</param>
/// <param name="SoruSayisi">
/// Cevap alanı uzunluğu: ayarda bitiş varsa o; yoksa satır sonu boşlukları kırpılmış en uzun cevap dizisi — anahtar satırı varsa
/// yalnızca anahtar satırlarından (öğrencinin fazladan işaretlediği boş sütunlar soru sayılmasın). Adım 2'de önerilir.
/// </param>
/// <param name="HataliSatirlar">Okunamayan satırlar (her biri <paramref name="Hatalar"/>'da da vardır); okunabildiyse numara ve adla.</param>
public record OptikOkumaSonucu(
    string Kodlama,
    int SoruSayisi,
    IReadOnlyList<OptikKaydi> Kayitlar,
    IReadOnlyList<DosyaMesaji> Hatalar,
    IReadOnlyList<DosyaMesaji> Uyarilar,
    IReadOnlyList<HataliOptikSatiri> HataliSatirlar)
{
    public int BosNumaraSayisi => Kayitlar.Count(k => k.NumaraBos);

    public int AnahtarSatiriSayisi => Kayitlar.Count(k => k.AnahtarSatiri);
}
