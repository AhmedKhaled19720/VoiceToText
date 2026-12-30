using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace VoiceToText.Services;

public sealed class PreparedAudio : IDisposable
{
    public string FilePath { get; }
    public string MimeType { get; }
    public string UploadFileName { get; }
    private readonly bool _deleteOnDispose;

    public PreparedAudio(string filePath, string mimeType, string uploadFileName, bool deleteOnDispose)
    {
        FilePath = filePath;
        MimeType = mimeType;
        UploadFileName = uploadFileName;
        _deleteOnDispose = deleteOnDispose;
    }

    public void Dispose()
    {
        if (!_deleteOnDispose) return;
        try
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
        catch
        {
            // Ignore cleanup errors for temp files
        }
    }
}

public sealed class AudioConverterService
{
    private const long MaxDirectBytes = 14 * 1024 * 1024; // 14 MB (safe for Gemini base64 & Groq 25MB limit)

    public static readonly HashSet<string> AudioExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ogg", ".opus", ".m4a", ".mp3", ".wav", ".aac", ".amr", ".flac", ".wma"
    };

    public static readonly HashSet<string> VideoExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp4", ".mkv", ".mov", ".avi", ".wmv", ".flv", ".webm", ".m4v", ".ts", ".3gp"
    };

    public static readonly HashSet<string> SupportedExtensions =
        new(AudioExtensions.Concat(VideoExtensions), StringComparer.OrdinalIgnoreCase);

    private static readonly HashSet<string> DirectApiExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".ogg", ".mp3", ".m4a", ".wav", ".flac", ".aac"
    };

    private static readonly HashSet<string> NativeWpfPlaybackExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".wav", ".m4a", ".wma", ".aac"
    };

    public bool IsSupported(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return !string.IsNullOrEmpty(ext) && SupportedExtensions.Contains(ext);
    }

    public bool IsVideo(string filePath)
    {
        var ext = Path.GetExtension(filePath);
        return !string.IsNullOrEmpty(ext) && VideoExtensions.Contains(ext);
    }

    public async Task<string> GetDurationTextAsync(string filePath, CancellationToken ct = default)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "ffprobe",
                Arguments = $"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 \"{filePath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process is null) return string.Empty;

            var output = await process.StandardOutput.ReadToEndAsync(ct);
            await process.WaitForExitAsync(ct);

            if (process.ExitCode == 0 &&
                double.TryParse(output.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
                seconds > 0)
            {
                var ts = TimeSpan.FromSeconds(seconds);
                return ts.TotalHours >= 1
                    ? ts.ToString(@"hh\:mm\:ss")
                    : ts.ToString(@"mm\:ss");
            }
        }
        catch
        {
            // ffprobe not found or failed
        }

        return string.Empty;
    }

    public async Task<PreparedAudio> PrepareForApiAsync(string inputPath, CancellationToken ct = default)
    {
        var fileInfo = new FileInfo(inputPath);
        var ext = fileInfo.Extension.ToLowerInvariant();

        bool needsConversion = !DirectApiExtensions.Contains(ext) || fileInfo.Length > MaxDirectBytes;

        if (!needsConversion)
        {
            return new PreparedAudio(
                inputPath,
                GetMimeType(ext),
                fileInfo.Name,
                deleteOnDispose: false);
        }

        // Convert to lightweight mono 16kHz MP3 (ideal for speech, tiny size, universal API support)
        var tempPath = Path.Combine(Path.GetTempPath(), $"vtt_{Guid.NewGuid():N}.mp3");
        bool isVideo = IsVideo(inputPath);
        var bitrate = (isVideo || fileInfo.Length > MaxDirectBytes) ? "32k" : "48k";

        try
        {
            await RunFfmpegAsync(
                $"-y -i \"{inputPath}\" -vn -ac 1 -ar 16000 -b:a {bitrate} \"{tempPath}\"",
                ct);
        }
        catch
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            throw;
        }

        return new PreparedAudio(
            tempPath,
            "audio/mpeg",
            Path.GetFileNameWithoutExtension(fileInfo.Name) + ".mp3",
            deleteOnDispose: true);
    }

    public async Task<(string Path, bool IsTemp)> PrepareForPlaybackAsync(string inputPath, CancellationToken ct = default)
    {
        var ext = Path.GetExtension(inputPath);
        if (NativeWpfPlaybackExtensions.Contains(ext))
            return (inputPath, false);

        var tempWav = Path.Combine(Path.GetTempPath(), $"vtt_play_{Guid.NewGuid():N}.wav");
        try
        {
            await RunFfmpegAsync($"-y -i \"{inputPath}\" -vn -ac 1 -ar 24000 \"{tempWav}\"", ct);
            return (tempWav, true);
        }
        catch
        {
            try { if (File.Exists(tempWav)) File.Delete(tempWav); } catch { }
            throw;
        }
    }

    private static async Task RunFfmpegAsync(string arguments, CancellationToken ct)
    {
        var psi = new ProcessStartInfo
        {
            FileName = "ffmpeg",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var process = Process.Start(psi)
            ?? throw new InvalidOperationException("تعذر تشغيل ffmpeg لتحويل صيغة الصوت.");

        var stderrTask = process.StandardError.ReadToEndAsync(ct);
        await process.WaitForExitAsync(ct);
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"فشل تحويل الملف الصوتي عبر ffmpeg. تأكد أن الملف سليم.\n{stderr.Trim()}");
        }
    }

    public static string GetMimeType(string ext) => ext.ToLowerInvariant() switch
    {
        ".ogg" => "audio/ogg",
        ".opus" => "audio/ogg",
        ".mp3" => "audio/mpeg",
        ".m4a" => "audio/mp4",
        ".wav" => "audio/wav",
        ".flac" => "audio/flac",
        ".aac" => "audio/aac",
        ".webm" => "audio/webm",
        _ => "application/octet-stream"
    };

    public static string FormatFileSize(long bytes)
    {
        if (bytes < 1024) return $"{bytes} B";
        if (bytes < 1024 * 1024) return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F2} MB";
    }
}
