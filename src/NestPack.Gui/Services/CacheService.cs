using System.IO;

namespace NestPack.Services;

public sealed class CacheEntryInfo
{
    public required string DirectoryPath { get; init; }
    public required string Hash { get; init; }
    public required string AppName { get; init; }
    public required string MainExe { get; init; }
    public long SizeBytes { get; init; }
    public DateTime PreparedUtc { get; init; }
}

public sealed record ClearCacheResult(int Removed, int Failed);

/// <summary>Reads and cleans the first-run cache shared with the native launcher stub.</summary>
public static class CacheService
{
    public static string NestPackDataDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NestPack");

    public static string CacheRoot => Path.Combine(NestPackDataDir, "Cache");

    public static List<CacheEntryInfo> Load()
    {
        var result = new List<CacheEntryInfo>();
        try
        {
            if (!Directory.Exists(CacheRoot)) return result;
            foreach (string dir in Directory.EnumerateDirectories(CacheRoot))
            {
                try
                {
                    string name = Path.GetFileName(dir);
                    if (name.Length != 32 || !name.All(Uri.IsHexDigit)) continue;
                    string ready = Path.Combine(dir, ".ready");
                    if (!File.Exists(ready)) continue;

                    string[] lines = File.ReadAllLines(ready);
                    string hash = lines.Length > 0 ? lines[0].Trim() : "";
                    if (!hash.StartsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
                    string appName = lines.Length > 1 && !string.IsNullOrWhiteSpace(lines[1]) ? lines[1].Trim() : "未知应用";
                    string mainExe = lines.Length > 2 ? lines[2].Trim() : "";
                    result.Add(new CacheEntryInfo
                    {
                        DirectoryPath = dir,
                        Hash = hash,
                        AppName = appName,
                        MainExe = mainExe,
                        SizeBytes = GetDirectorySize(dir),
                        PreparedUtc = File.GetLastWriteTimeUtc(ready),
                    });
                }
                catch
                {
                    // Skip incomplete or unreadable entries.
                }
            }
        }
        catch
        {
            // Cache root unreadable; treat as empty.
        }
        return result.OrderByDescending(e => e.PreparedUtc).ToList();
    }

    public static ClearCacheResult ClearAll()
    {
        int removed = 0, failed = 0;
        try
        {
            if (!Directory.Exists(CacheRoot)) return new ClearCacheResult(0, 0);
            foreach (string dir in Directory.EnumerateDirectories(CacheRoot))
            {
                if (TryDeleteDirectory(dir)) removed++;
                else failed++;
            }
            foreach (string file in Directory.EnumerateFiles(CacheRoot))
            {
                try
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                    File.Delete(file);
                    removed++;
                }
                catch
                {
                    failed++;
                }
            }
        }
        catch
        {
            failed++;
        }
        return new ClearCacheResult(removed, failed);
    }

    public static bool TryDeleteDirectory(string path)
    {
        try
        {
            if (!Directory.Exists(path)) return true;
            ClearReadOnly(new DirectoryInfo(path));
            Directory.Delete(path, true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void ClearReadOnly(DirectoryInfo dir)
    {
        try
        {
            if ((dir.Attributes & FileAttributes.ReadOnly) != 0)
                dir.Attributes &= ~FileAttributes.ReadOnly;
            foreach (FileInfo file in dir.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                try
                {
                    if ((file.Attributes & FileAttributes.ReadOnly) != 0)
                        file.Attributes &= ~FileAttributes.ReadOnly;
                }
                catch { }
            }
            foreach (DirectoryInfo sub in dir.EnumerateDirectories("*", SearchOption.AllDirectories))
            {
                try
                {
                    if ((sub.Attributes & FileAttributes.ReadOnly) != 0)
                        sub.Attributes &= ~FileAttributes.ReadOnly;
                }
                catch { }
            }
        }
        catch { }
    }

    public static long GetDirectorySize(string dir)
    {
        long total = 0;
        try
        {
            foreach (string file in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
            {
                try { total += new FileInfo(file).Length; } catch { }
            }
        }
        catch { }
        return total;
    }
}
