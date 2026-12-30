namespace VoiceToText.Models;

public sealed class TranscriptionHistoryItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string FileName { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string ModeName { get; set; } = string.Empty;
    public string DurationText { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;

    public string PreviewText
    {
        get
        {
            var singleLine = Text.Replace("\r", " ").Replace("\n", " ").Trim();
            return singleLine.Length > 70 ? singleLine[..70] + "..." : singleLine;
        }
    }

    public string TimeLabel => CreatedAt.ToString("yyyy/MM/dd HH:mm");
}
