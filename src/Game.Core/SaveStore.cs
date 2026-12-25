using System.Text.Json;

namespace Game.Core;

public sealed record SaveData(
    int SchemaVersion,
    float? BestTimeSeconds,
    string BestRank,
    int HighScore,
    int RunsCompleted);

/// <summary>Reads and writes versioned save data inside LocalApplicationData.</summary>
public sealed class SaveStore
{
  private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
  private readonly string _filePath;

  public SaveStore(string? customFilePath = null)
  {
    if (!string.IsNullOrWhiteSpace(customFilePath))
    {
      _filePath = customFilePath;
      return;
    }

    var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    _filePath = Path.Combine(root, "NeonBreach", "save.json");
  }

  public SaveData Load()
  {
    if (!File.Exists(_filePath))
    {
      return new SaveData(1, null, "-", 0, 0);
    }

    try
    {
      var json = File.ReadAllText(_filePath);
      var parsed = JsonSerializer.Deserialize<SaveData>(json, JsonOptions);
      return parsed ?? new SaveData(1, null, "-", 0, 0);
    }
    catch (Exception ex) when (ex is JsonException or IOException)
    {
      return new SaveData(1, null, "-", 0, 0);
    }
  }

  public SaveData RecordVictory(float clearSeconds, string rank, int score)
  {
    var current = Load();
    float? bestTime = current.BestTimeSeconds is { } prev
        ? MathF.Min(prev, clearSeconds)
        : clearSeconds;
    var bestRank = RankScore(rank) >= RankScore(current.BestRank) ? rank : current.BestRank;

    var updated = new SaveData(
        SchemaVersion: 1,
        BestTimeSeconds: bestTime,
        BestRank: bestRank,
        HighScore: Math.Max(current.HighScore, score),
        RunsCompleted: current.RunsCompleted + 1);

    var dir = Path.GetDirectoryName(_filePath);
    if (!string.IsNullOrEmpty(dir))
    {
      Directory.CreateDirectory(dir);
    }
    File.WriteAllText(_filePath, JsonSerializer.Serialize(updated, JsonOptions));
    return updated;
  }

  private static int RankScore(string rank) => rank switch
  {
    "S" => 3,
    "A" => 2,
    "B" => 1,
    _ => 0,
  };
}
