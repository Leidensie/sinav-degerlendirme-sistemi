using Npgsql;

namespace Sds.Infrastructure.Veritabani;

/// <summary>
/// Bağlantı dizesini Npgsql biçimine getirir. Neon ve Render gibi barındırma servisleri bağlantıyı
/// <c>postgresql://kullanici:sifre@sunucu/veritabani?sslmode=require</c> biçiminde verir; Npgsql bunu doğrudan okuyamaz.
/// Anahtar=değer biçimindeki dize olduğu gibi kalır.
/// </summary>
public static class BaglantiDizesi
{
    public static string Normallestir(string baglanti)
    {
        var dize = baglanti.Trim();
        if (!dize.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            && !dize.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return dize;
        }

        if (!Uri.TryCreate(dize, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            throw new InvalidOperationException("Veritabanı bağlantı adresi okunamadı (postgresql://kullanici:sifre@sunucu/veritabani biçiminde olmalı).");
        }

        var b = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? 5432 : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        };

        var kullaniciBilgisi = uri.UserInfo.Split(':', 2);
        if (kullaniciBilgisi[0].Length > 0)
        {
            b.Username = Uri.UnescapeDataString(kullaniciBilgisi[0]);
        }

        if (kullaniciBilgisi.Length == 2)
        {
            b.Password = Uri.UnescapeDataString(kullaniciBilgisi[1]);
        }

        foreach (var parca in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var esittir = parca.IndexOf('=');
            var anahtar = Uri.UnescapeDataString(esittir < 0 ? parca : parca[..esittir]).ToLowerInvariant();
            var deger = esittir < 0 ? string.Empty : Uri.UnescapeDataString(parca[(esittir + 1)..]);
            switch (anahtar)
            {
                case "sslmode":
                    b.SslMode = SslKipi(deger);
                    break;
                case "sslrootcert":
                    b.RootCertificate = deger;
                    break;
                case "connect_timeout":
                    if (int.TryParse(deger, out var sn))
                    {
                        b.Timeout = sn;
                    }

                    break;
                case "channel_binding":
                    b.ChannelBinding = deger.ToLowerInvariant() switch
                    {
                        "disable" => ChannelBinding.Disable,
                        "require" => ChannelBinding.Require,
                        _ => ChannelBinding.Prefer,
                    };
                    break;
                case "application_name":
                    b.ApplicationName = deger;
                    break;

                // libpq'ye özgü, Npgsql'de karşılığı olmayan diğer seçenekler yok sayılır.
            }
        }

        return b.ConnectionString;
    }

    private static SslMode SslKipi(string deger) => deger.ToLowerInvariant() switch
    {
        "disable" => SslMode.Disable,
        "allow" => SslMode.Allow,
        "prefer" => SslMode.Prefer,
        "require" => SslMode.Require,
        "verify-ca" => SslMode.VerifyCA,
        "verify-full" => SslMode.VerifyFull,
        _ => throw new InvalidOperationException($"Bilinmeyen sslmode değeri: '{deger}'."),
    };
}
