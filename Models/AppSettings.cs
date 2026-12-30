namespace VoiceToText.Models;

public enum TranscriptionProvider
{
    Gemini,
    Groq
}

public enum TranscriptionMode
{
    ExactEgyptian,
    CleanEgyptian,
    Summary
}

public enum AppLanguage
{
    Arabic,
    English
}

public sealed class AppSettings
{
    public AppLanguage Language { get; set; } = AppLanguage.Arabic;
    public TranscriptionProvider Provider { get; set; } = TranscriptionProvider.Gemini;
    public TranscriptionMode Mode { get; set; } = TranscriptionMode.ExactEgyptian;
    public string GeminiModel { get; set; } = "gemini-2.5-flash";
    public string GroqModel { get; set; } = "whisper-large-v3";
    public string? EncryptedGeminiApiKey { get; set; }
    public string? EncryptedGroqApiKey { get; set; }
    public bool AutoCopyResult { get; set; } = true;
    public bool AutoTranscribeOnDrop { get; set; } = true;
    public bool SeparateSpeakers { get; set; } = false;
}
