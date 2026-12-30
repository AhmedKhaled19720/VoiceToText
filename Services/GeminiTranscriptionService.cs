using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using VoiceToText.Models;

namespace VoiceToText.Services;

public sealed class GeminiTranscriptionService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(3)
    };

    public async Task<string> TranscribeAsync(
        PreparedAudio audio,
        string apiKey,
        string model,
        TranscriptionMode mode,
        bool separateSpeakers = false,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Gemini API أولاً من زر الإعدادات.");

        var audioBytes = await File.ReadAllBytesAsync(audio.FilePath, ct);
        var base64Audio = Convert.ToBase64String(audioBytes);
        var prompt = BuildPrompt(mode, separateSpeakers);

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = audio.MimeType,
                                data = base64Audio
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.1
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));
        }

        return ParseResponse(responseBody);
    }

    public async Task<string> TranslateTextAsync(
        string text,
        bool toEnglish,
        string apiKey,
        string model,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Gemini API أولاً من زر الإعدادات.");

        var prompt = toEnglish
            ? "Translate the following Egyptian Arabic / Arabic transcript into natural, clear, professional English. Preserve speaker labels (e.g., Speaker 1, Speaker 2) if present. Output only the translation without any intro:\n\n" + text
            : "حوّل النص التالي إلى اللغة العربية الفصحى السليمة والواضحة مع الحفاظ على كامل المعنى وتسميات المتحدثين (الشخص الأول، الشخص الثاني...) إن وجدت. اكتب النص المحوّل مباشرة بدون مقدمات:\n\n" + text;

        var payload = new
        {
            contents = new[] { new { parts = new object[] { new { text = prompt } } } },
            generationConfig = new { temperature = 0.2 }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));

        return ParseResponse(responseBody);
    }

    public async Task<string> SummarizeTextAsync(
        string transcriptText,
        string apiKey,
        string model,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new InvalidOperationException("من فضلك أدخل مفتاح Gemini API أولاً من زر الإعدادات.");

        var prompt =
            "لخّص النص التالي (المفرّغ من رسالة صوتية أو فيديو بالعامية المصرية) في نقاط واضحة ومنظمة ومختصرة بالعامية المصرية أو عربية بسيطة.\n" +
            "اذكر كل التفاصيل المهمة: الأسماء، الأرقام، المواعيد، القرارات، والطلبات.\n" +
            "لو النص فيه أكتر من متحدث (الشخص الأول، الشخص الثاني...) وضّح خلاصة كلام أو موقف كل شخص.\n" +
            "اكتب الملخص مباشرة بدون أي مقدمات:\n\n" +
            transcriptText;

        var payload = new
        {
            contents = new[]
            {
                new
                {
                    parts = new object[]
                    {
                        new { text = prompt }
                    }
                }
            },
            generationConfig = new
            {
                temperature = 0.2
            }
        };

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-goog-api-key", apiKey.Trim());

        using var response = await Http.SendAsync(request, ct);
        var responseBody = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(FormatApiError(response.StatusCode, responseBody));
        }

        return ParseResponse(responseBody);
    }

    private static string BuildPrompt(TranscriptionMode mode, bool separateSpeakers)
    {
        var basePrompt = mode switch
        {
            TranscriptionMode.ExactEgyptian =>
                "فرّغ التسجيل الصوتي ده لنص عربي بدقة عالية جداً بالعامية المصرية زي ما المتكلم قالها بالظبط، بدون ترجمة للفصحى وبدون اختصار أو إضافة أي كلام من عندك. " +
                "لو فيه كلمات إنجليزية أو أسماء تقنية اكتبها زي ما هي، وحط علامات ترقيم بسيطة ومناسبة لتسهيل القراءة. " +
                "اكتب النص المفرّغ فقط بدون أي مقدمات أو تعليقات.",

            TranscriptionMode.CleanEgyptian =>
                "فرّغ التسجيل الصوتي ده لنص عربي بالعامية المصرية بدقة عالية، مع تنظيف التأتأة والوقفات الزيادة (زي: أممم، آه، يعني اللي ملهاش معنى) وترتيب الجمل في فقرات مريحة للقراءة مع الحفاظ التام على المعنى واللهجة المصرية. " +
                "اكتب النص فقط بدون أي مقدمات أو تعليقات.",

            TranscriptionMode.Summary =>
                "اسمع التسجيل الصوتي ده (بالعامية المصرية) وطلّع منه ملخص واضح ومنظم في نقاط سريعة بالعامية المصرية أو عربية بسيطة، واذكر فيه كل التفاصيل المهمة زي الأرقام والمواعيد والأسماء والطلبات. " +
                "اكتب الملخص مباشرة بدون مقدمات.",

            _ => "فرّغ التسجيل الصوتي ده لنص عربي بالعامية المصرية بدقة عالية بدون مقدمات."
        };

        if (!separateSpeakers)
            return basePrompt;

        if (mode == TranscriptionMode.Summary)
        {
            return basePrompt + "\n\n" +
                "مهم جداً — تمييز المتحدثين: ميّز بين الأصوات المختلفة في الكلام، واكتب ملخص كلام أو موقف كل متحدث بالترتيب باستخدام التنسيق ده بالظبط:\n" +
                "الشخص الأول: ...\n" +
                "الشخص الثاني: ...\n" +
                "الشخص الثالث: ...\n" +
                "(وهكذا حسب عدد المتحدثين، مع الحفاظ على نفس رقم كل شخص لو اتكلم أكتر من مرة).";
        }

        return basePrompt + "\n\n" +
            "مهم جداً — تمييز المتحدثين: ميّز بدقة بين الأصوات المختلفة في التسجيل واكتب كل جملة أو دور في سطر مستقل بالترتيب باستخدام التنسيق ده بالظبط:\n" +
            "الشخص الأول: كلام الشخص الأول\n" +
            "الشخص الثاني: كلام الشخص الثاني\n" +
            "الشخص الثالث: كلام الشخص الثالث\n" +
            "حافظ على ثبات رقم كل متحدث طول التسجيل (يعني لو الشخص الأول رجع يتكلم تاني اكتبه (الشخص الأول:) تاني). لو في متحدث واحد فقط اكتبه (الشخص الأول:). اكتب التفريغ فقط بدون أي مقدمات.";
    }

    private static string ParseResponse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("لم يرجع Gemini أي نص من هذا التسجيل الصوتي.");
        }

        var sb = new StringBuilder();
        var firstCandidate = candidates[0];
        if (firstCandidate.TryGetProperty("content", out var content) &&
            content.TryGetProperty("parts", out var parts))
        {
            foreach (var part in parts.EnumerateArray())
            {
                if (part.TryGetProperty("text", out var textProp))
                {
                    sb.Append(textProp.GetString());
                }
            }
        }

        var result = sb.ToString().Trim();
        if (string.IsNullOrWhiteSpace(result))
            throw new InvalidOperationException("التسجيل الصوتي لا يحتوي على كلام واضح أو لم يتم التعرف عليه.");

        return result;
    }

    private static string FormatApiError(HttpStatusCode statusCode, string body)
    {
        string detail = ExtractErrorMessage(body);
        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
                $"مفتاح Gemini API غير صحيح أو لا يملك الصلاحية.\n{detail}",
            HttpStatusCode.TooManyRequests =>
                $"تم تجاوز الحد المجاني المؤقت لـ Gemini API. انتظر دقيقة وجرب تاني أو جرّب موديل تاني.\n{detail}",
            HttpStatusCode.BadRequest =>
                $"طلب غير صالح لـ Gemini API (تأكد من اسم الموديل وسلامة الملف).\n{detail}",
            _ => $"خطأ من Gemini API ({(int)statusCode}): {detail}"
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
