using Sds.Application.Sinavlar;
using Sds.Domain.Eslestirme;
using Sds.Domain.Optik;
using Sds.Domain.Sinavlar;

namespace Sds.Application.Eslestirme;

/// <param name="Kitapcik">Optikte okunan kitapçık.</param>
/// <param name="EtkinKitapcik">Puanlamada kullanılacak kitapçık; belirsizse boş.</param>
/// <param name="KitapcikSecilmeli">Birden fazla kitapçıklı sınavda kitapçığı belirsiz kayıt (eşleşirse seçilmesi gerekir).</param>
/// <param name="AdUyumsuz">Eşleşmiş kaydın adı listedekiyle uyumlu görünmüyor (kontrol edilmesi için ipucu).</param>
public record EslestirmeOptikDto(
    Guid Id,
    int SatirNo,
    string OgrenciNo,
    bool NumaraBos,
    string AdSoyad,
    string? Kitapcik,
    string? SeciliKitapcik,
    string? EtkinKitapcik,
    bool KitapcikSecilmeli,
    Guid? EslesenListeId,
    EslesmeKaynagi? EslesmeKaynagi,
    bool GozArdi,
    bool AdUyumsuz);

/// <param name="HataliOptikSatirNo">Öğrenci eşleşmemişse ve numarası optik dosyasının okunamayan bir satırında geçiyorsa o satır.</param>
public record EslestirmeListeDto(
    Guid Id,
    int DosyaSira,
    int SatirNo,
    string OgrenciNo,
    string AdSoyad,
    Guid? EslesenOptikId,
    bool GozArdi,
    int? HataliOptikSatirNo);

/// <param name="FarkliHane">Benzer numara önerisinde farklı olan, okunamayan hane önerisinde ilk okunamayan hane (0 tabanlı); ad önerisinde boş.</param>
public record EslesmeOnerisiDto(Guid OptikId, Guid ListeId, OneriTuru Tur, int? FarkliHane);

/// <param name="OptikEslesmemis">Eşleşmemiş ve göz ardı edilmemiş optik kaydı.</param>
/// <param name="Girmedi">İleri'de girmedi sayılacak (eşleşmemiş, göz ardı edilmemiş) liste öğrencisi.</param>
public record EslestirmeSayilari(
    int OptikToplam,
    int OptikEslesmemis,
    int OptikGozArdi,
    int ListeToplam,
    int ListeEslesmemis,
    int ListeGozArdi,
    int Eslesen,
    int Oneri);

public record EslestirmeDto(
    SinavDto Sinav,
    IReadOnlyList<EslestirmeOptikDto> Optik,
    IReadOnlyList<EslestirmeListeDto> Liste,
    IReadOnlyList<EslesmeOnerisiDto> Oneriler,
    IReadOnlyList<HataliOptikSatiri> HataliSatirlar,
    IReadOnlyList<string> Kitapciklar,
    EslestirmeSayilari Sayilar,
    IReadOnlyList<string> TamamlanmaHatalari,
    bool Tamamlandi);

public record EslesmeIstegi(Guid OptikId, Guid ListeId);

/// <param name="Kaynak">Yalnızca <c>Oneri</c> (benzer numara önerisini onaylama) ya da <c>Elle</c>.</param>
public record EslestirIstegi(IReadOnlyList<EslesmeIstegi>? Ciftler, EslesmeKaynagi Kaynak);

public record EslesmeCozIstegi(Guid OptikId);

public record GozArdiIstegi(IReadOnlyList<Guid>? OptikIdleri, IReadOnlyList<Guid>? ListeIdleri, bool GozArdi);

/// <param name="Kitapcik">Boşsa optikteki değere dönülür.</param>
public record KitapcikSecIstegi(Guid OptikId, string? Kitapcik);
