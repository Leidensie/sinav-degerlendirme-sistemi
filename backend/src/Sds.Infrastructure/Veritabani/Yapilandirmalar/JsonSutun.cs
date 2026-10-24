using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sds.Application.Ayarlar;

namespace Sds.Infrastructure.Veritabani.Yapilandirmalar;

/// <summary>Değer nesnelerini (liste, kayıt) <c>jsonb</c> sütununda saklar; değişiklik takibi JSON karşılaştırmasıyla yapılır.</summary>
internal static class JsonSutun
{
    public static PropertyBuilder<T> JsonOlarak<T>(this PropertyBuilder<T> p)
        where T : class?
    {
        var karsilastirici = new ValueComparer<T>(
            (a, b) => Yaz(a) == Yaz(b),
            v => Yaz(v).GetHashCode(),
            v => Oku<T>(Yaz(v)));
        p.HasConversion(v => Yaz(v), s => Oku<T>(s), karsilastirici).HasColumnType("jsonb");
        return p;
    }

    private static string Yaz<T>(T? deger) => JsonSerializer.Serialize(deger, SistemAyarlari.Json);

    private static T Oku<T>(string json) => JsonSerializer.Deserialize<T>(json, SistemAyarlari.Json)!;
}
