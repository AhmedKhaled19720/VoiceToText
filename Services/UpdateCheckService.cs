using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace VoiceToText.Services;

public sealed record UpdateCheckResult(
    bool Success,
    bool HasUpdate,
    string CurrentVersion,
    string? LatestVersion,
    string? ReleaseUrl,
    string Message);

public sealed class UpdateCheckService
{
    // ضع اسم حسابك والمستودع هنا بعد الرفع على GitHub، مثال: "Medox/VoiceToText"
    public const string GitHubRepo = "AhmedKhaled19720/VoiceToText";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(10)
    };

    public static string CurrentVersion
    {
        get
        {
            var ver = Assembly.GetExecutingAssembly().GetName().Version;
            return ver is null ? "1.0.0" : $"{ver.Major}.{ver.Minor}.{ver.Build}";
        }
    }

    public async Task<UpdateCheckResult> CheckForUpdatesAsync(CancellationToken ct = default)
    {
        var current = CurrentVersion;

        if (string.IsNullOrWhiteSpace(GitHubRepo))
        {
            return new UpdateCheckResult(
                Success: false,
                HasUpdate: false,
                CurrentVersion: current,
                LatestVersion: null,
                ReleaseUrl: null,
                Message: $"الإصدار الحالي v{current}. لم يتم ربط مستودع GitHub بعد (حدّث GitHubRepo في UpdateCheckService.cs).");
        }

        try
        {
            var url = $"https://api.github.com/repos/{GitHubRepo}/releases/latest";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.UserAgent.ParseAdd($"VoiceToText/{current}");

            using var res = await Http.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                return new UpdateCheckResult(false, false, current, null, null,
                    $"تعذر فحص التحديثات (HTTP {(int)res.StatusCode}).");
            }

            var json = await res.Content.ReadAsStringAsync(ct);
            using var doc = JsonDocument.Parse(json);
            var tag = doc.RootElement.GetProperty("tag_name").GetString()?.TrimStart('v', 'V') ?? current;
            var htmlUrl = doc.RootElement.TryGetProperty("html_url", out var urlProp)
                ? urlProp.GetString()
                : $"https://github.com/{GitHubRepo}/releases/latest";

            bool hasUpdate = Version.TryParse(tag, out var latestVer) &&
                             Version.TryParse(current, out var currentVer) &&
                             latestVer > currentVer;

            return new UpdateCheckResult(
                Success: true,
                HasUpdate: hasUpdate,
                CurrentVersion: current,
                LatestVersion: tag,
                ReleaseUrl: htmlUrl,
                Message: hasUpdate
                    ? $"يتوفر إصدار جديد v{tag} (الإصدار الحالي v{current})."
                    : $"أنت تستخدم أحدث إصدار بالفعل (v{current}).");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(false, false, current, null, null,
                $"تعذر الاتصال بـ GitHub لفحص التحديثات: {ex.Message}");
        }
    }
}
