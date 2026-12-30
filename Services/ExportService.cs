using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using VoiceToText.Models;

namespace VoiceToText.Services;

public static class ExportService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static void ExportTranscript(
        string outputPath,
        string fileName,
        string providerName,
        string durationText,
        string originalText,
        string summaryText,
        bool showingSummary,
        bool isArabic)
    {
        var ext = Path.GetExtension(outputPath).ToLowerInvariant();
        var activeText = showingSummary && !string.IsNullOrWhiteSpace(summaryText)
            ? summaryText
            : originalText;

        string content = ext switch
        {
            ".md" => BuildMarkdown(fileName, providerName, durationText, originalText, summaryText, isArabic),
            ".html" => BuildHtml(fileName, providerName, durationText, originalText, summaryText, isArabic),
            ".json" => JsonSerializer.Serialize(new
            {
                fileName,
                provider = providerName,
                duration = durationText,
                exportedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                transcript = originalText,
                summary = string.IsNullOrWhiteSpace(summaryText) ? null : summaryText
            }, JsonOpts),
            ".csv" => BuildTranscriptCsv(fileName, providerName, durationText, originalText, summaryText),
            ".srt" => BuildSrt(activeText, durationText),
            _ => activeText
        };

        // Use UTF-8 with BOM for CSV so Excel displays Arabic properly
        var encoding = ext == ".csv" ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: true) : Encoding.UTF8;
        File.WriteAllText(outputPath, content, encoding);
    }

    public static void ExportHistory(string outputPath, IReadOnlyList<TranscriptionHistoryItem> items, bool isArabic)
    {
        var ext = Path.GetExtension(outputPath).ToLowerInvariant();

        string content = ext switch
        {
            ".json" => JsonSerializer.Serialize(items, JsonOpts),
            ".csv" => BuildHistoryCsv(items),
            ".md" => BuildHistoryMarkdown(items),
            ".html" => BuildHistoryHtml(items, isArabic),
            _ => BuildHistoryText(items)
        };

        var encoding = ext == ".csv" ? new UTF8Encoding(encoderShouldEmitUTF8Identifier: true) : Encoding.UTF8;
        File.WriteAllText(outputPath, content, encoding);
    }

    private static string BuildMarkdown(string fileName, string provider, string duration, string original, string summary, bool isArabic)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {fileName}");
        sb.AppendLine();
        sb.AppendLine(isArabic ? $"- **المحرك:** {provider}" : $"- **Provider:** {provider}");
        if (!string.IsNullOrWhiteSpace(duration))
            sb.AppendLine(isArabic ? $"- **المدة:** {duration}" : $"- **Duration:** {duration}");
        sb.AppendLine(isArabic ? $"- **تاريخ التصدير:** {DateTime.Now:yyyy-MM-dd HH:mm}" : $"- **Exported:** {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine();

        if (!string.IsNullOrWhiteSpace(summary))
        {
            sb.AppendLine(isArabic ? "## الملخص" : "## Summary");
            sb.AppendLine(summary.Trim());
            sb.AppendLine();
        }

        sb.AppendLine(isArabic ? "## النص المستخرج" : "## Transcript");
        sb.AppendLine(original.Trim());
        return sb.ToString();
    }

    private static string BuildHtml(string fileName, string provider, string duration, string original, string summary, bool isArabic)
    {
        var dir = isArabic ? "rtl" : "ltr";
        var encTitle = WebUtility.HtmlEncode(fileName);
        var encOrig = WebUtility.HtmlEncode(original.Replace("\r\n", "\n")).Replace("\n", "<br/>");
        var encSum = string.IsNullOrWhiteSpace(summary) ? "" : WebUtility.HtmlEncode(summary.Replace("\r\n", "\n")).Replace("\n", "<br/>");
        var meta = string.IsNullOrWhiteSpace(duration) ? provider : $"{provider} • {duration}";
        var sumHeading = isArabic ? "الملخص" : "Summary";
        var transHeading = isArabic ? "النص المستخرج" : "Transcript";

        var summaryBlock = string.IsNullOrWhiteSpace(encSum)
            ? ""
            : $"<section class='card'><h2>{sumHeading}</h2><p>{encSum}</p></section>";

        return $@"<!DOCTYPE html>
<html lang='{(isArabic ? "ar" : "en")}' dir='{dir}'>
<head>
<meta charset='utf-8'/>
<title>{encTitle}</title>
<style>
  body {{ font-family: 'Segoe UI', Tahoma, sans-serif; background:#0b0f19; color:#f8fafc; margin:0; padding:32px; line-height:1.75; }}
  .wrap {{ max-width:820px; margin:auto; }}
  .meta {{ color:#94a3b8; font-size:13px; margin-bottom:20px; }}
  .card {{ background:#111827; border:1px solid #1f2937; border-radius:14px; padding:20px 24px; margin-bottom:18px; }}
  h1 {{ margin:0 0 6px; font-size:22px; }}
  h2 {{ margin:0 0 10px; font-size:16px; color:#34d399; }}
</style>
</head>
<body>
  <div class='wrap'>
    <h1>{encTitle}</h1>
    <div class='meta'>{WebUtility.HtmlEncode(meta)} • {DateTime.Now:yyyy-MM-dd HH:mm}</div>
    {summaryBlock}
    <section class='card'><h2>{transHeading}</h2><p>{encOrig}</p></section>
  </div>
</body>
</html>";
    }

    private static string BuildTranscriptCsv(string fileName, string provider, string duration, string original, string summary)
    {
        var sb = new StringBuilder();
        sb.AppendLine("FileName,Provider,Duration,Transcript,Summary");
        sb.AppendLine($"{Csv(fileName)},{Csv(provider)},{Csv(duration)},{Csv(original)},{Csv(summary)}");
        return sb.ToString();
    }

    private static string BuildSrt(string text, string durationText)
    {
        var rawLines = text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                           .Select(l => l.Trim())
                           .Where(l => !string.IsNullOrWhiteSpace(l));

        var lines = new List<string>();
        foreach (var line in rawLines)
        {
            var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length <= 12)
            {
                lines.Add(line);
            }
            else
            {
                for (int i = 0; i < words.Length; i += 12)
                    lines.Add(string.Join(' ', words.Skip(i).Take(12)));
            }
        }

        double totalSec = TryParseDurationSeconds(durationText);
        double perLine = totalSec > 0 && lines.Count > 0 ? Math.Max(2.0, totalSec / lines.Count) : 4.0;

        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            var start = TimeSpan.FromSeconds(i * perLine);
            var end = TimeSpan.FromSeconds((i + 1) * perLine);
            sb.AppendLine((i + 1).ToString());
            sb.AppendLine($"{FormatSrtTime(start)} --> {FormatSrtTime(end)}");
            sb.AppendLine(lines[i]);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildHistoryCsv(IReadOnlyList<TranscriptionHistoryItem> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Timestamp,FileName,Provider,Mode,Duration,Text");
        foreach (var item in items)
        {
            sb.AppendLine($"{Csv(item.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"))},{Csv(item.FileName)},{Csv(item.ProviderName)},{Csv(item.ModeName)},{Csv(item.DurationText)},{Csv(item.Text)}");
        }
        return sb.ToString();
    }

    private static string BuildHistoryMarkdown(IReadOnlyList<TranscriptionHistoryItem> items)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# VoiceToText — History Export");
        sb.AppendLine($"Exported: {DateTime.Now:yyyy-MM-dd HH:mm}");
        sb.AppendLine();
        foreach (var item in items)
        {
            sb.AppendLine($"## {item.FileName}");
            sb.AppendLine($"- **{item.ProviderName}** • {item.TimeLabel}" + (string.IsNullOrWhiteSpace(item.DurationText) ? "" : $" • {item.DurationText}"));
            sb.AppendLine();
            sb.AppendLine(item.Text);
            sb.AppendLine();
            sb.AppendLine("---");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static string BuildHistoryHtml(IReadOnlyList<TranscriptionHistoryItem> items, bool isArabic)
    {
        var dir = isArabic ? "rtl" : "ltr";
        var cards = new StringBuilder();
        foreach (var item in items)
        {
            cards.AppendLine($"<section class='card'><h2>{WebUtility.HtmlEncode(item.FileName)}</h2>" +
                             $"<div class='meta'>{WebUtility.HtmlEncode(item.ProviderName)} • {WebUtility.HtmlEncode(item.TimeLabel)}</div>" +
                             $"<p>{WebUtility.HtmlEncode(item.Text.Replace("\r\n", "\n")).Replace("\n", "<br/>")}</p></section>");
        }

        return $@"<!DOCTYPE html>
<html lang='{(isArabic ? "ar" : "en")}' dir='{dir}'>
<head>
<meta charset='utf-8'/>
<title>VoiceToText History</title>
<style>
  body {{ font-family: 'Segoe UI', Tahoma, sans-serif; background:#0b0f19; color:#f8fafc; margin:0; padding:32px; line-height:1.75; }}
  .wrap {{ max-width:860px; margin:auto; }}
  .meta {{ color:#94a3b8; font-size:12px; margin-bottom:10px; }}
  .card {{ background:#111827; border:1px solid #1f2937; border-radius:14px; padding:18px 22px; margin-bottom:16px; }}
  h1 {{ margin:0 0 18px; font-size:22px; }}
  h2 {{ margin:0 0 4px; font-size:16px; color:#34d399; }}
</style>
</head>
<body><div class='wrap'><h1>VoiceToText — History ({items.Count})</h1>{cards}</div></body>
</html>";
    }

    private static string BuildHistoryText(IReadOnlyList<TranscriptionHistoryItem> items)
    {
        var sb = new StringBuilder();
        foreach (var item in items)
        {
            sb.AppendLine($"=== {item.FileName} ({item.ProviderName} • {item.TimeLabel}) ===");
            sb.AppendLine(item.Text);
            sb.AppendLine();
        }
        return sb.ToString();
    }

    private static double TryParseDurationSeconds(string durationText)
    {
        if (string.IsNullOrWhiteSpace(durationText)) return 0;
        return TimeSpan.TryParseExact(durationText, [@"mm\:ss", @"hh\:mm\:ss"], null, out var ts)
            ? ts.TotalSeconds
            : 0;
    }

    private static string FormatSrtTime(TimeSpan ts) =>
        $"{(int)ts.TotalHours:00}:{ts.Minutes:00}:{ts.Seconds:00},{ts.Milliseconds:000}";

    private static string Csv(string? value)
    {
        var v = value ?? string.Empty;
        if (v.Length > 0 && (v[0] == '=' || v[0] == '+' || v[0] == '-' || v[0] == '@'))
            v = "'" + v;
        return "\"" + v.Replace("\"", "\"\"") + "\"";
    }
}
