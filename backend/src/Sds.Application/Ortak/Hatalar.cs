namespace Sds.Application.Ortak;

/// <summary>İstenen kayıt yok (HTTP 404).</summary>
public class BulunamadiHatasi(string mesaj) : Exception(mesaj);

/// <summary>Kimlik doğrulanamadı (HTTP 401).</summary>
public class KimlikDogrulamaHatasi(string mesaj) : Exception(mesaj);
