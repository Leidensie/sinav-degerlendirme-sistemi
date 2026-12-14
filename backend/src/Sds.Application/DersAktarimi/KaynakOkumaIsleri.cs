namespace Sds.Application.DersAktarimi;

public enum OkumaDurumu
{
    Calisiyor = 1,
    Bitti = 2,
    Hata = 3,
}

/// <summary>Arka planda okunan bir kaynağın durumu ("x / y ders kontrol edildi").</summary>
/// <param name="Hata">Okuma başarısızsa kullanıcıya gösterilecek Türkçe mesaj.</param>
public record KaynakOkumaDurumu(Guid Id, string Kaynak, OkumaDurumu Durum, int Kontrol, int Toplam, string? Hata);

/// <summary>Biten okumanın verisi; önizleme ve uygulama bundan yapılır (kaynak yeniden okunmaz).</summary>
public record KaynakOkumaSonucu(DersVerisi Veri, string KaynakAdi, string Etiket);

/// <summary>
/// Uzun süren kaynak okumaları (Bologna sitesi) için bellek içi iş listesi. Bir bölümde aynı kaynaktan aynı anda tek okuma çalışır (ikinci istek
/// çalışanı döndürür); biten okumalar belli bir süre sonra unutulur. İşler yalnız başlatıldıkları bölümden görülür.
/// </summary>
public interface IKaynakOkumaIsleri
{
    KaynakOkumaDurumu Baslat(Guid bolumId, IDersVeriKaynagi kaynak, DersKaynagiIstegi istek, string etiket);

    /// <summary>İşin durumu; iş yoksa, süresi dolduysa ya da başka bölümünse null.</summary>
    KaynakOkumaDurumu? Durum(Guid isId, Guid bolumId);

    /// <summary>Biten işin verisi; iş bitmediyse ya da yoksa null.</summary>
    KaynakOkumaSonucu? Sonuc(Guid isId, Guid bolumId);
}
