using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.Extensions.Logging;
using Sds.Application.YapayZeka;
using Sds.Domain.Sinavlar;

namespace Sds.Infrastructure.YapayZeka;

/// <summary>Ortam değişkenlerinden: <c>YapayZeka__ApiKey</c>, <c>YapayZeka__Model</c>, isteğe bağlı <c>YapayZeka__ApiUrl</c>.</summary>
public class YapayZekaAyarlari
{
    public const string VarsayilanModel = "gemini-flash-latest";
    public const string VarsayilanApiUrl = "https://generativelanguage.googleapis.com/v1beta";

    public string? ApiKey { get; set; }
    public string? Model { get; set; }
    public string? ApiUrl { get; set; }
    public int ZamanAsimiSaniye { get; set; } = 120;

    /// <summary>Geçici sunucu hatasında (500, 502, 503, 504) tek yeniden denemeden önceki bekleme. Gemini yoğunken 503 sık görülür.</summary>
    public TimeSpan YenidenDenemeBekleme { get; set; } = TimeSpan.FromSeconds(3);

    public string EtkinModel => string.IsNullOrWhiteSpace(Model) ? VarsayilanModel : Model.Trim();
    public string EtkinApiUrl => string.IsNullOrWhiteSpace(ApiUrl) ? VarsayilanApiUrl : ApiUrl.Trim().TrimEnd('/');
}

/// <summary>
/// Google Gemini ile <see cref="IYapayZekaServisi"/> (GEREKSINIMLER-v2 §8). <c>generateContent</c> uç noktası, yapılandırılmış JSON yanıt
/// (<c>responseSchema</c>) ile çağrılır. Anahtar yalnız <c>x-goog-api-key</c> başlığında gider; loglara ve hata mesajlarına yazılmaz.
/// PDF doğrudan (inline), DOCX ise metne çevrilerek gönderilir. Öğrenci adı ya da numarası hiçbir istekte yoktur: girdiler soru/çıktı
/// metinleri ve toplu sayılardır (<see cref="DegerlendirmeVerisi"/>).
/// </summary>
public class GeminiYapayZekaServisi(HttpClient http, YapayZekaAyarlari ayarlar, ILogger<GeminiYapayZekaServisi> logger) : IYapayZekaServisi
{
    /// <summary>Türkçe karakterler kaçışsız gider: daha az token, model metni olduğu gibi görür.</summary>
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
    };

    public YapayZekaDurumu Durum => new(true, ayarlar.EtkinModel, $"Yapay zeka: Google Gemini ({ayarlar.EtkinModel}).");

    public async Task<KitapcikAyristirmasi> KitapcikAyristirAsync(KitapcikBelgesi belge, CancellationToken ct = default)
    {
        var parcalar = new JsonArray { Metin(Istemler.KitapcikAyristirma) };
        if (belge.IcerikTuru == "application/pdf")
        {
            parcalar.Add(new JsonObject
            {
                ["inline_data"] = new JsonObject { ["mime_type"] = "application/pdf", ["data"] = Convert.ToBase64String(belge.Icerik) },
            });
        }
        else
        {
            parcalar.Add(Metin("KİTAPÇIK METNİ:\n" + DocxMetni(belge.Icerik)));
        }

        var yanit = await CagirAsync<AyristirmaYaniti>(parcalar, Semalar.Ayristirma, ct);
        var sorular = (yanit.Sorular ?? []).Select(s => new SoruMetni(
            s.SoruNo,
            s.Metin ?? string.Empty,
            (s.Secenekler ?? []).Where(x => !string.IsNullOrWhiteSpace(x.Harf))
                .GroupBy(x => x.Harf!.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First().Metin?.Trim() ?? string.Empty),
            string.IsNullOrWhiteSpace(s.DogruCevap) ? null : s.DogruCevap.Trim().ToUpperInvariant(),
            s.Puan,
            s.Okunamadi)).ToList();
        return new KitapcikAyristirmasi(sorular, (yanit.Uyarilar ?? []).Where(u => !string.IsNullOrWhiteSpace(u)).ToList());
    }

    public async Task<IReadOnlyList<SoruEslemeOnerisi>> KitapcikEslemeOnerAsync(
        IReadOnlyList<SoruMetni> aSorulari, string kitapcik, IReadOnlyList<SoruMetni> kitapcikSorulari, CancellationToken ct = default)
    {
        var metin = new StringBuilder(Istemler.KitapcikEsleme.Replace("{K}", kitapcik))
            .Append("\n\nA KİTAPÇIĞI:\n").Append(SorulariYaz(aSorulari))
            .Append($"\n\n{kitapcik} KİTAPÇIĞI:\n").Append(SorulariYaz(kitapcikSorulari));
        var yanit = await CagirAsync<EslemeYaniti>([Metin(metin.ToString())], Semalar.Esleme, ct);
        return (yanit.Eslemeler ?? []).Select(e => new SoruEslemeOnerisi(e.KitapcikSoruNo, e.ASoruNo, e.SikEslemesi, e.Gerekce)).ToList();
    }

    public async Task<IReadOnlyList<SoruCiktiOnerisi>> SoruCiktiOnerAsync(
        IReadOnlyList<SoruMetni> sorular, IReadOnlyList<CiktiMetni> ciktilar, CancellationToken ct = default)
    {
        var metin = new StringBuilder(Istemler.CiktiOnerisi)
            .Append("\n\nÖĞRENME ÇIKTILARI:\n").AppendJoin('\n', ciktilar.Select(c => $"{c.Sira}. {c.Aciklama}"))
            .Append("\n\nSORULAR:\n").Append(SorulariYaz(sorular));
        var yanit = await CagirAsync<CiktiYaniti>([Metin(metin.ToString())], Semalar.Cikti, ct);
        return (yanit.Oneriler ?? []).Select(o => new SoruCiktiOnerisi(o.SoruNo, o.Birincil, o.Ikincil, o.Gerekce)).ToList();
    }

    public async Task<string> DegerlendirmeUretAsync(DegerlendirmeVerisi veri, CancellationToken ct = default)
    {
        var metin = Istemler.Degerlendirme + "\n\nANALİZ VERİSİ (JSON):\n" + JsonSerializer.Serialize(veri, Json);
        var yanit = await CagirAsync<DegerlendirmeYaniti>([Metin(metin)], Semalar.Degerlendirme, ct);
        return yanit.Metin ?? string.Empty;
    }

    private async Task<T> CagirAsync<T>(JsonArray parcalar, JsonObject sema, CancellationToken ct)
    {
        var govde = new JsonObject
        {
            ["contents"] = new JsonArray { new JsonObject { ["role"] = "user", ["parts"] = parcalar } },
            ["generationConfig"] = new JsonObject { ["responseMimeType"] = "application/json", ["responseSchema"] = sema },
        };
        var govdeMetni = govde.ToJsonString(Json);
        using var zaman = CancellationTokenSource.CreateLinkedTokenSource(ct);
        zaman.CancelAfter(TimeSpan.FromSeconds(ayarlar.ZamanAsimiSaniye));
        var yanit = await GonderAsync(govdeMetni, zaman, ct);
        if (GeciciHata(yanit.StatusCode))
        {
            logger.LogWarning("Gemini {Durum} döndü (model {Model}); bir kez yeniden deneniyor", (int)yanit.StatusCode, ayarlar.EtkinModel);
            yanit.Dispose();
            await Task.Delay(ayarlar.YenidenDenemeBekleme, ct);
            yanit = await GonderAsync(govdeMetni, zaman, ct);
        }

        using (yanit)
        {
            var icerik = await yanit.Content.ReadAsStringAsync(ct);
            if (!yanit.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini {Durum} döndü (model {Model})", (int)yanit.StatusCode, ayarlar.EtkinModel);
                throw new YapayZekaHatasi(HataMesaji(yanit.StatusCode));
            }

            try
            {
                return Coz<T>(icerik);
            }
            catch (YapayZekaHatasi)
            {
                // İçerik loglanmaz (soru metni olabilir); yalnız tanı için yanıtın biçimi.
                logger.LogWarning("Gemini yanıtı çözülemedi (model {Model}): {Tani}", ayarlar.EtkinModel, Tani<T>(icerik));
                throw;
            }
        }
    }

    /// <summary>Çözülemeyen yanıtın içeriksiz özeti: bitiş nedeni, metin uzunluğu, JSON hatasının yeri.</summary>
    internal static string Tani<T>(string icerik)
    {
        try
        {
            var aday = JsonNode.Parse(icerik)?["candidates"]?[0];
            var metin = string.Concat((aday?["content"]?["parts"]?.AsArray() ?? []).Select(p => p?["text"]?.GetValue<string>()));
            string hata;
            try
            {
                JsonSerializer.Deserialize<T>(metin, Json);
                hata = "yok";
            }
            catch (JsonException ex)
            {
                hata = $"{ex.Path} (satır {ex.LineNumber}, konum {ex.BytePositionInLine})";
            }

            return $"finishReason={aday?["finishReason"]}, metin {metin.Length} karakter, JSON hatası: {hata}";
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException)
        {
            return $"yanıt JSON değil ({icerik.Length} karakter)";
        }
    }

    private async Task<HttpResponseMessage> GonderAsync(string govde, CancellationTokenSource zaman, CancellationToken ct)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, $"{ayarlar.EtkinApiUrl}/models/{Uri.EscapeDataString(ayarlar.EtkinModel)}:generateContent")
        {
            Content = new StringContent(govde, Encoding.UTF8, "application/json"),
        };
        istek.Headers.Add("x-goog-api-key", ayarlar.ApiKey);
        try
        {
            return await http.SendAsync(istek, zaman.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new YapayZekaHatasi("Yapay zeka zamanında yanıt vermedi. Biraz sonra yeniden deneyin ya da bu adımı elle tamamlayın.");
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Gemini'ye ulaşılamadı");
            throw new YapayZekaHatasi("Yapay zeka servisine ulaşılamıyor. İnternet bağlantısını kontrol edin ya da bu adımı elle tamamlayın.");
        }
    }

    private static bool GeciciHata(HttpStatusCode durum) => (int)durum is 500 or 502 or 503 or 504;

    /// <summary>Yanıttan modelin JSON metnini çıkarır ve çözer. Engellenen, yarıda kalan ya da bozuk yanıt <see cref="YapayZekaHatasi"/> olur.</summary>
    internal static T Coz<T>(string icerik)
    {
        try
        {
            var kok = JsonNode.Parse(icerik);
            if (kok?["promptFeedback"]?["blockReason"] is { } engel)
            {
                throw new YapayZekaHatasi($"Yapay zeka isteği güvenlik filtresine takıldı ({engel}).");
            }

            var aday = kok?["candidates"]?[0];
            if (aday?["finishReason"]?.GetValue<string>() == "MAX_TOKENS")
            {
                throw new YapayZekaHatasi("Yapay zeka yanıtı çok uzun olduğu için yarıda kesildi. Daha kısa bir belgeyle deneyin.");
            }

            var metin = string.Concat((aday?["content"]?["parts"]?.AsArray() ?? []).Select(p => p?["text"]?.GetValue<string>()));
            return JsonSerializer.Deserialize<T>(metin, Json) ?? throw new JsonException("boş");
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException)
        {
            throw new YapayZekaHatasi("Yapay zekanın yanıtı okunamadı. Yeniden deneyin ya da bu adımı elle tamamlayın.");
        }
    }

    internal static string HataMesaji(HttpStatusCode durum) => (int)durum switch
    {
        400 => "Yapay zeka isteği reddedildi. Model adı (YapayZeka__Model) ya da gönderilen dosya geçersiz olabilir.",
        401 or 403 => "Yapay zeka API anahtarı geçersiz ya da yetkisiz (YapayZeka__ApiKey).",
        404 => "Yapay zeka modeli bulunamadı. YapayZeka__Model değerini kontrol edin.",
        429 => "Yapay zeka kullanım kotası doldu. Biraz sonra yeniden deneyin ya da bu adımı elle tamamlayın.",
        _ => "Yapay zeka servisi şu an yanıt vermiyor. Biraz sonra yeniden deneyin ya da bu adımı elle tamamlayın.",
    };

    internal static string DocxMetni(byte[] icerik)
    {
        try
        {
            using var akis = new MemoryStream(icerik);
            using var belge = WordprocessingDocument.Open(akis, false);
            var govde = belge.MainDocumentPart?.Document?.Body;
            return govde is null
                ? string.Empty
                : string.Join('\n', govde.Descendants<DocumentFormat.OpenXml.Wordprocessing.Paragraph>().Select(p => p.InnerText));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new YapayZekaHatasi("DOCX dosyası açılamadı. Dosyanın bozuk olmadığından emin olun ya da PDF yükleyin.");
        }
    }

    private static string SorulariYaz(IReadOnlyList<SoruMetni> sorular) =>
        string.Join("\n", sorular.Select(s =>
            $"{s.SoruNo}) {(s.Okunamadi && s.Metin.Length == 0 ? "[okunamadı]" : s.Metin)}" +
            string.Concat(s.Secenekler.OrderBy(p => p.Key).Select(p => $"\n   {p.Key}) {p.Value}"))));

    private static JsonObject Metin(string metin) => new() { ["text"] = metin };

    private sealed record AyristirmaYaniti(List<AyristirilanSoru>? Sorular, List<string>? Uyarilar);

    private sealed record AyristirilanSoru(int SoruNo, string? Metin, List<Secenek>? Secenekler, string? DogruCevap, decimal? Puan, bool Okunamadi);

    private sealed record Secenek(string? Harf, string? Metin);

    private sealed record EslemeYaniti(List<EslemeOgesi>? Eslemeler);

    private sealed record EslemeOgesi(int KitapcikSoruNo, int? ASoruNo, string? SikEslemesi, string? Gerekce);

    private sealed record CiktiYaniti(List<CiktiOgesi>? Oneriler);

    private sealed record CiktiOgesi(int SoruNo, int? Birincil, int? Ikincil, string? Gerekce);

    private sealed record DegerlendirmeYaniti(string? Metin);
}
