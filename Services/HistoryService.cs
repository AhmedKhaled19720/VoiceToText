using System.IO;
using System.Text;
using System.Text.Json;
using VoiceToText.Models;

namespace VoiceToText.Services;

public sealed class HistoryService
{
    private const int MaxItems = 50;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly string _historyDir;
    private readonly string _historyPath;

    public HistoryService()
    {
        _historyDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "VoiceToText");
        _historyPath = Path.Combine(_historyDir, "history.json");
    }

    public List<TranscriptionHistoryItem> Load()
    {
        try
        {
            if (!File.Exists(_historyPath))
                return [];

            var json = File.ReadAllText(_historyPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<List<TranscriptionHistoryItem>>(json) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Save(List<TranscriptionHistoryItem> items)
    {
        Directory.CreateDirectory(_historyDir);
        var trimmed = items.Take(MaxItems).ToList();
        var json = JsonSerializer.Serialize(trimmed, JsonOptions);
        File.WriteAllText(_historyPath, json, Encoding.UTF8);
    }
}
