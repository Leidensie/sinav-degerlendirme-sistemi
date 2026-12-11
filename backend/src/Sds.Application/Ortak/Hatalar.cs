namespace Sds.Application.Ortak;

/// <summary>İstenen kayıt yok (HTTP 404).</summary>
public class BulunamadiHatasi(string mesaj) : Exception(mesaj);

/// <summary>Kimlik doğrulanamadı (HTTP 401).</summary>
public class KimlikDogrulamaHatasi(string mesaj) : Exception(mesaj);

/// <summary>Kullanıcının bu kayıt üzerinde yetkisi yok (HTTP 403): başka bölümün kullanıcısı ya da dersi gibi.</summary>
public class YetkisizHatasi(string mesaj = "Bu işlem için yetkiniz yok.") : Exception(mesaj);
