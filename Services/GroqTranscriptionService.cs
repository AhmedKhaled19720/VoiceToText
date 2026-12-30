using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace VoiceToText.Services;

public sealed class GroqTranscriptionService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(3)
    };

    private const string EgyptianHintPrompt =
        "تفريغ رسالة صوتية على واتساب باللهجة العامية المصرية: " +
        "إزيك يا صاحبي عامل إيه، تمام الحمد لله، بص يا سيدي، مفيش مشكلة، يلا بينا، إن شاء الله، عايز أقولك حاجة.";

    public async Task<string> TranscribeAsync(
        PreparedAudio audio,
        string apiKey,
        string model,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Groq API أولاً من زر الإعدادات.");

        using var form = new MultipartFormDataContent();

        var fileBytes = await File.ReadAllBytesAsync(audio.FilePath, ct);
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(audio.MimeType);
        form.Add(fileContent, "file", audio.UploadFileName);

        form.Add(new StringContent(model), "model");
        form.Add(new StringContent("ar"), "language");
        form.Add(new StringContent("json"), "response_format");
        form.Add(new StringContent("0"), "temperature");
        form.Add(new StringContent(EgyptianHintPrompt), "prompt");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/audio/transcriptions")
        {
            Content = form
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));
        }

        using var doc = JsonDocument.Parse(responseBody);
        if (doc.RootElement.TryGetProperty("text", out var textProp))
        {
            var text = textProp.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(text))
                return text;
        }

        throw new InvalidOperationException("لم يرجع Groq أي نص من هذا التسجيل الصوتي.");
    }

    public async Task<string> SummarizeTextAsync(
        string transcriptText,
        string apiKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Groq API أولاً من زر الإعدادات.");

        var payload = new
        {
            model = "llama-3.3-70b-versatile",
            temperature = 0.2,
            messages = new[]
            {
                new
                {
                    role = "system",
                    content = "أنت مساعد ذكي متخصص في تلخيص النصوص المفرّغة من فويسات وفيديوهات بالعامية المصرية في نقاط واضحة ومنظمة مع ذكر كل التفاصيل المهمة (الأسماء، الأرقام، المواعيد، الطلبات). اكتب الملخص مباشرة بدون مقدمات."
                },
                new
                {
                    role = "user",
                    content = "لخّص النص التالي في نقاط سريعة وواضحة:\n\n" + transcriptText
                }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));
        }

        using var doc = JsonDocument.Parse(responseBody);
        if (doc.RootElement.TryGetProperty("choices", out var choices) &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var msg) &&
            msg.TryGetProperty("content", out var content))
        {
            var summary = content.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(summary))
                return summary;
        }

        throw new InvalidOperationException("لم يرجع Groq أي ملخص لهذا النص.");
    }

    public async Task<string> TranslateTextAsync(
        string text,
        bool toEnglish,
        string apiKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Groq API أولاً من زر الإعدادات.");

        var systemPrompt = toEnglish
            ? "Translate the provided Arabic/Egyptian Arabic transcript into clear, natural English. Preserve speaker labels if present. Output only the translation."
            : "حوّل النص التالي إلى عربية فصحى واضحة وسليمة مع الحفاظ على المعنى وتسميات المتحدثين إن وجدت. اكتب النص مباشرة بدون مقدمات.";

        var payload = new
        {
            model = "llama-3.3-70b-versatile",
            temperature = 0.2,
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = text }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions")
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));

        using var doc = JsonDocument.Parse(responseBody);
        if (doc.RootElement.TryGetProperty("choices", out var choices) &&
            choices.GetArrayLength() > 0 &&
            choices[0].TryGetProperty("message", out var msg) &&
            msg.TryGetProperty("content", out var content))
        {
            var translated = content.GetString()?.Trim();
            if (!string.IsNullOrWhiteSpace(translated))
                return translated;
        }

        throw new InvalidOperationException("لم يرجع Groq أي ترجمة لهذا النص.");
    }

    private static string FormatApiError(HttpStatusCode statusCode, string body)
    {
        string detail = ExtractErrorMessage(body);
        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                $"مفتاح Groq API غير صحيح.\n{detail}",
            HttpStatusCode.TooManyRequests =>
                $"تم تجاوز الحد المؤقت لـ Groq API. انتظر لحظات وجرب تاني.\n{detail}",
            HttpStatusCode.RequestEntityTooLarge =>
                $"حجم الملف الصوتي أكبر من المسموح في Groq API.\n{detail}",
            _ => $"خطأ من Groq API ({(int)statusCode}): {detail}"
        };
    }

    private static string ExtractErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg))
            {
                return msg.GetString() ?? body;
            }
        }
        catch
        {
            // ignore
        }

        return body.Length > 250 ? body[..250] + "..." : body;
    }
}
