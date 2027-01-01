using System.Globalization;
using System.IO;
using NestPack.Localization;

namespace NestPack.Services;

public static class Format
{
    public static string Bytes(long bytes)
    {
        if (bytes < 0) bytes = 0;
        if (bytes < 1024) return bytes + " B";
        double value = bytes;
        string[] units = { "KB", "MB", "GB", "TB" };
        int unit = -1;
        do
        {
            value /= 1024.0;
            unit++;
        } while (value >= 1024.0 && unit < units.Length - 1);

        string fmt = value >= 100 ? "0" : value >= 10 ? "0.0" : "0.##";
        return value.ToString(fmt, CultureInfo.InvariantCulture) + " " + units[unit];
    }

    public static string LocalTime(DateTime utc)
    {
        DateTime local = utc.Kind == DateTimeKind.Utc ? utc.ToLocalTime() : utc;
        DateTime now = DateTime.Now;
        if (local.Date == now.Date) return string.Format(Loc.T("time.today"), local.ToString("HH:mm"));
        if (local.Date == now.Date.AddDays(-1)) return string.Format(Loc.T("time.yesterday"), local.ToString("HH:mm"));
        if (local.Year == now.Year) return local.ToString("MM-dd HH:mm");
        return local.ToString("yyyy-MM-dd");
    }

    public static string SafeFileName(string? name)
    {
        string s = (name ?? "").Trim();
        if (s.Length == 0) s = "MyApp";
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            s = s.Replace(c, '_');
        }
        s = s.Trim().TrimEnd('.', ' ');
        if (s.Length > 60) s = s[..60].Trim();
        return s.Length == 0 ? "MyApp" : s;
    }
}
