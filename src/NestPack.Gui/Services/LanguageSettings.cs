using System.IO;
using System.Text.Json;

namespace NestPack.Services;

/// <summary>Persists the optional language override in %LOCALAPPDATA%\NestPack\settings.json.</summary>
public static class LanguageSettings
{
    private sealed class SettingsData
    {
        public string Language { get; set; } = "auto";
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NestPack", "settings.json");

    /// <summary>"auto" follows Windows; otherwise a supported language code.</summary>
    public static string OverrideCode { get; set; } = "auto";

    public static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            SettingsData? data = JsonSerializer.Deserialize<SettingsData>(File.ReadAllText(FilePath), JsonOptions);
            if (data is not null && !string.IsNullOrWhiteSpace(data.Language)) OverrideCode = data.Language.Trim();
        }
        catch
        {
            OverrideCode = "auto";
        }
    }

    public static void Save()
    {
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(new SettingsData { Language = OverrideCode }, JsonOptions));
        }
        catch
        {
            // Settings persistence is optional.
        }
    }
}
