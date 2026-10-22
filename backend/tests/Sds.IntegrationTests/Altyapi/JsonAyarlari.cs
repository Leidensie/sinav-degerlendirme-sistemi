using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sds.IntegrationTests.Altyapi;

public static class JsonAyarlari
{
    /// <summary>API ile aynı: camelCase, enum'lar metin.</summary>
    public static readonly JsonSerializerOptions Api = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };
}
