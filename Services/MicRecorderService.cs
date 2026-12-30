using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace VoiceToText.Services;

public sealed class MicRecorderService : IDisposable
{
    private const string Alias = "VoiceToTextMic";

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int mciSendString(string command, StringBuilder? buffer, int bufferSize, IntPtr hwndCallback);

    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

    public bool IsRecording { get; private set; }
    public string? CurrentFilePath { get; private set; }
    public DateTime RecordingStartedAt { get; private set; }

    public void StartRecording()
    {
        if (IsRecording) return;

        // Ensure clean state
        mciSendString($"close {Alias}", null, 0, IntPtr.Zero);

        var tempDir = Path.Combine(Path.GetTempPath(), "VoiceToText");
        Directory.CreateDirectory(tempDir);
        CurrentFilePath = Path.Combine(tempDir, $"mic_{DateTime.Now:yyyyMMdd_HHmmss}.wav");

        CheckMci(mciSendString($"open new Type waveaudio Alias {Alias}", null, 0, IntPtr.Zero));
        CheckMci(mciSendString($"set {Alias} time format ms bitspersample 16 channels 1 samplespersec 16000 alignment 2 bytespersec 32000", null, 0, IntPtr.Zero));
        CheckMci(mciSendString($"record {Alias}", null, 0, IntPtr.Zero));

        RecordingStartedAt = DateTime.Now;
        IsRecording = true;
    }

    public string StopRecording()
    {
        if (!IsRecording || string.IsNullOrWhiteSpace(CurrentFilePath))
            throw new InvalidOperationException("No active recording.");

        try
        {
            CheckMci(mciSendString($"stop {Alias}", null, 0, IntPtr.Zero));
            CheckMci(mciSendString($"save {Alias} \"{CurrentFilePath}\"", null, 0, IntPtr.Zero));
            return CurrentFilePath;
        }
        finally
        {
            mciSendString($"close {Alias}", null, 0, IntPtr.Zero);
            IsRecording = false;
        }
    }

    public void CancelRecording()
    {
        if (!IsRecording) return;
        mciSendString($"stop {Alias}", null, 0, IntPtr.Zero);
        mciSendString($"close {Alias}", null, 0, IntPtr.Zero);
        IsRecording = false;

        if (!string.IsNullOrWhiteSpace(CurrentFilePath) && File.Exists(CurrentFilePath))
        {
            try { File.Delete(CurrentFilePath); } catch { }
        }
        CurrentFilePath = null;
    }

    private static void CheckMci(int err)
    {
        if (err == 0) return;
        var sb = new StringBuilder(256);
        mciGetErrorString(err, sb, sb.Capacity);
        throw new InvalidOperationException($"Microphone error: {sb}");
    }

    public void Dispose()
    {
        CancelRecording();
    }
}
