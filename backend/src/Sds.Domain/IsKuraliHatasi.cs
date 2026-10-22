namespace Sds.Domain;

/// <summary>Bir iş kuralı ihlal edildiğinde fırlatılır. Mesaj kullanıcıya gösterilebilir (Türkçe).</summary>
public class IsKuraliHatasi(string mesaj) : Exception(mesaj);
