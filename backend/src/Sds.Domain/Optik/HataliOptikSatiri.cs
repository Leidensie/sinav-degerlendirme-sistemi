namespace Sds.Domain.Optik;

/// <summary>
/// Okunamayan optik satırı (örn. çok kısa). Satırdan okunabildiyse numara ve ad da tutulur; eşleştirme adımında
/// "bu öğrenci girmedi görünüyor çünkü optik satırı hatalı" uyarısı bunlarla verilir.
/// </summary>
public record HataliOptikSatiri(int SatirNo, string? OgrenciNo, string? AdSoyad, string Mesaj);
