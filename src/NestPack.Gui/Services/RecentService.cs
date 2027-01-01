using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NestPack.Services;

public sealed class RecentItem
{
    public string AppName { get; set; } = "";
    public string OutputPath { get; set; } = "";
    public long SizeBytes { get; set; }
    public int FileCount { get; set; }
    public DateTime CreatedUtc { get; set; }

    [JsonIgnore]
    public string Subtitle => Format.Bytes(SizeBytes) + " · " + Format.LocalTime(CreatedUtc);
}

public static class RecentService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NestPack", "recent.json");

    public static List<RecentItem> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<RecentItem>();
            var items = JsonSerializer.Deserialize<List<RecentItem>>(File.ReadAllText(FilePath), JsonOptions);
            if (items is null) return new List<RecentItem>();
            return items.Where(i => !string.IsNullOrWhiteSpace(i.OutputPath) && File.Exists(i.OutputPath))
                .OrderByDescending(i => i.CreatedUtc)
                .Take(3)
                .ToList();
        }
        catch
        {
            return new List<RecentItem>();
        }
    }

    public static void Save(IEnumerable<RecentItem> items)
    {
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(items.Take(3).ToList(), JsonOptions));
        }
        catch
        {
            // Recent history is a convenience only; never fail the build because of it.
        }
    }
}
