namespace Sds.Domain.Kullanicilar;

/// <summary>Kullanıcı rolleri. "Admin + Öğretim Üyesi" iki bayrağın birlikte verilmesiyle ifade edilir.</summary>
[Flags]
public enum Rol
{
    Yok = 0,
    Admin = 1,
    OgretimUyesi = 2,
}
