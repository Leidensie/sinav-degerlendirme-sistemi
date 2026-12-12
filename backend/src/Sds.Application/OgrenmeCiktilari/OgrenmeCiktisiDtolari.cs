using Sds.Application.Sinavlar;
using Sds.Domain.Dersler;

namespace Sds.Application.OgrenmeCiktilari;

/// <param name="Cevaplar">Kitapçığın anahtarındaki doğru şıklar (eşleştirmede yardımcı olarak gösterilir).</param>
/// <param name="ASorulari">Kaydedilmiş eşleme (<c>ASorulari[j - 1]</c> = j. sorunun A karşılığı); A kitapçığında ya da kaydedilmediyse boş.</param>
/// <param name="SikEslemeleri">Soru sırasıyla şık eşlemeleri ("CABD"); girilmediyse boş.</param>
public record KitapcikDto(
    string Kitapcik, IReadOnlyList<string> Cevaplar, IReadOnlyList<decimal> Puanlar, IReadOnlyList<int>? ASorulari, IReadOnlyList<string?>? SikEslemeleri = null);

/// <param name="ToplamPuan">Bağlı soruların A kitapçığındaki puan toplamı.</param>
public record SinavCiktisiDto(Guid Id, Guid OgrenmeCiktisiId, int Sira, string Kod, string Aciklama, IReadOnlyList<int> Sorular, decimal ToplamPuan);

/// <param name="Hazir">Not düzenleme tamamlandı; adım açık.</param>
/// <param name="SoruPuanlari">A kitapçığına göre soru puanları.</param>
/// <param name="Kitapciklar">A dahil tüm kitapçıklar.</param>
/// <param name="Uyarilar">Kaydetmeyi engellemeyen çıktı uyarıları.</param>
/// <param name="TamamlanmaHatalari">"Kaydet ve Analizi Gör"ü engelleyen eksikler.</param>
public record OgrenmeCiktilariDto(
    SinavDto Sinav,
    string DersKodu,
    bool Hazir,
    bool Tamamlandi,
    int SoruSayisi,
    IReadOnlyList<decimal> SoruPuanlari,
    bool KitapcikEslemesiGerekli,
    bool KitapcikEslemesiTamam,
    IReadOnlyList<KitapcikDto> Kitapciklar,
    IReadOnlyList<string> EslemeUyarilari,
    IReadOnlyList<SinavCiktisiDto> Ciktilar,
    IReadOnlyList<string> Uyarilar,
    IReadOnlyList<string> TamamlanmaHatalari);

/// <summary>Kitapçık → A eşlemesi (B, C, D).</summary>
/// <param name="SikEslemeleri">İsteğe bağlı (§8b): kitapçık → soru sırasıyla şık eşlemesi.</param>
public record KitapcikEslemesiIstegi(
    IReadOnlyDictionary<string, IReadOnlyList<int>>? Eslemeler, IReadOnlyDictionary<string, IReadOnlyList<string?>>? SikEslemeleri = null);

/// <param name="OgrenmeCiktisiId">Katalogdan (Getir / kopyala) gelen ya da daha önce kaydedilen çıktının kimliği; yeni çıktıda boş.</param>
public record CiktiGirdisiDto(Guid? OgrenmeCiktisiId, string Aciklama, IReadOnlyList<int>? Sorular);

public record CiktilarIstegi(IReadOnlyList<CiktiGirdisiDto>? Ciktilar);

/// <param name="Uygun">Soru sayısı bu sınavla aynı; eşleştirme kopyalanabilir.</param>
public record KopyaKaynagiDto(
    Guid SinavId, string Yil, Donem Donem, SinavTuru Tur, int? SoruSayisi, bool Uygun, IReadOnlyList<KopyaCiktisi> Ciktilar);
