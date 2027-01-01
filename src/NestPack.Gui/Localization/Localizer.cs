using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace NestPack.Localization;

/// <summary>Lightweight embedded-JSON localization with automatic Windows language detection.</summary>
public static class Loc
{
    private const string ResourcePrefix = "NestPack.Locales.";
    private static readonly Dictionary<string, Dictionary<string, string>> All = new(StringComparer.OrdinalIgnoreCase);
    private static Dictionary<string, string> _fallback = new();
    private static Dictionary<string, string> _current = new();
    private static bool _loaded;

    public static string Current { get; private set; } = "en";
    public static bool IsRtl => Current == "ar" || Current == "he";
    public static event Action? Changed;

    public static void Initialize(string? overrideCode)
    {
        LoadAll();
        SetLanguage(string.IsNullOrWhiteSpace(overrideCode) ? "auto" : overrideCode, notify: false);
    }

    public static void SetLanguage(string code, bool notify = true)
    {
        LoadAll();
        string resolved = Resolve(code);
        if (!All.TryGetValue(resolved, out Dictionary<string, string>? table) || table.Count == 0)
        {
            resolved = "en";
            table = All.TryGetValue("en", out Dictionary<string, string>? en) ? en : new Dictionary<string, string>();
        }

        var merged = new Dictionary<string, string>(_fallback, StringComparer.OrdinalIgnoreCase);
        foreach (var pair in table) merged[pair.Key] = pair.Value;
        _current = merged;
        Current = resolved;
        if (notify) Changed?.Invoke();
    }

    public static string T(string key)
    {
        if (_current.TryGetValue(key, out string? value) && value.Length > 0) return value;
        if (_fallback.TryGetValue(key, out string? en) && en.Length > 0) return en;
        return key;
    }

    public static string F(string key, params object?[] args) => string.Format(CultureInfo.CurrentCulture, T(key), args);

    /// <summary>Finds the best supported language for a Windows language tag (e.g. zh-Hans-CN, pt-BR).</summary>
    public static string? MatchTag(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        string lower = tag.Replace('_', '-').ToLowerInvariant();
        if (lower.StartsWith("zh", StringComparison.Ordinal))
        {
            bool traditional = lower.Contains("hant") || lower.Contains("-tw") || lower.Contains("-hk") || lower.Contains("-mo");
            return traditional ? "zh-Hant" : "zh-Hans";
        }
        if (lower.StartsWith("pt", StringComparison.Ordinal))
        {
            return lower.Contains("-pt") ? "pt-PT" : "pt-BR";
        }
        if (lower.StartsWith("nb", StringComparison.Ordinal) || lower.StartsWith("no", StringComparison.Ordinal) || lower.StartsWith("nn", StringComparison.Ordinal)) return "nb";
        if (lower.StartsWith("iw", StringComparison.Ordinal)) return "he";
        if (lower.StartsWith("in", StringComparison.Ordinal)) return "id";

        int dash = lower.IndexOf('-');
        string primary = dash > 0 ? lower[..dash] : lower;
        foreach (LanguageInfo lang in Languages.All)
        {
            if (string.Equals(lang.Code, lower, StringComparison.OrdinalIgnoreCase)) return lang.Code;
            if (string.Equals(lang.Code, primary, StringComparison.OrdinalIgnoreCase)) return lang.Code;
        }
        return null;
    }

    /// <summary>Default language for "auto": Chinese on Chinese Windows, English on all other systems.</summary>
    public static string DetectSystemLanguage()
    {
        try
        {
            foreach (string tag in Windows.Globalization.ApplicationLanguages.Languages)
            {
                string? match = MatchTag(tag);
                return match is "zh-Hans" or "zh-Hant" ? match : "en";
            }
        }
        catch
        {
            // Fall through to .NET culture detection.
        }

        try
        {
            string? match = MatchTag(CultureInfo.CurrentUICulture.Name);
            return match is "zh-Hans" or "zh-Hant" ? match : "en";
        }
        catch
        {
            // Ignore and use English.
        }
        return "en";
    }

    private static string Resolve(string code)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Equals("auto", StringComparison.OrdinalIgnoreCase))
        {
            return DetectSystemLanguage();
        }
        return MatchTag(code) ?? "en";
    }

    private static void LoadAll()
    {
        if (_loaded) return;
        _loaded = true;
        try
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (!name.StartsWith(ResourcePrefix, StringComparison.OrdinalIgnoreCase) || !name.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) continue;
                string code = name[ResourcePrefix.Length..^5];
                try
                {
                    using Stream? stream = asm.GetManifestResourceStream(name);
                    if (stream is null) continue;
                    var table = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
                    if (table is not null && table.Count > 0) All[code] = table;
                }
                catch
                {
                    // Skip malformed locale files; English fallback stays available.
                }
            }
        }
        catch
        {
            // Leave empty; T() returns keys.
        }

        if (All.TryGetValue("en", out Dictionary<string, string>? en)) _fallback = en;
    }
}
