using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace NestPack.Bundle;

public sealed class VersionInfoData
{
    public required string AppName { get; init; }
    public required string AppVersion { get; init; }
    public string Publisher { get; init; } = "";
    public required string OriginalFileName { get; init; }
    public string LegalCopyright { get; init; } = "";
}

/// <summary>Builds a standard RT_VERSION (VS_VERSIONINFO) resource for a bundled executable.</summary>
public static class VersionInfoBuilder
{
    public static byte[] Build(VersionInfoData data)
    {
        var (v1, v2, v3, v4) = ParseVersion(data.AppVersion);
        string appName = Limit(data.AppName, 180);
        string version = Limit(string.IsNullOrWhiteSpace(data.AppVersion) ? "1.0.0" : data.AppVersion, 64);
        string publisher = Limit(string.IsNullOrWhiteSpace(data.Publisher) ? appName : data.Publisher, 180);
        string original = Limit(data.OriginalFileName, 200);
        string copyright = Limit(data.LegalCopyright, 240);

        // VS_FIXEDFILEINFO (52 bytes)
        var fixedInfo = new byte[52];
        var s = fixedInfo.AsSpan();
        BinaryPrimitives.WriteUInt32LittleEndian(s[0..4], 0xFEEF04BD); // dwSignature
        BinaryPrimitives.WriteUInt32LittleEndian(s[4..8], 0x00010000); // dwStrucVersion
        uint ms = MakeVersionDword(v1, v2);
        uint ls = MakeVersionDword(v3, v4);
        BinaryPrimitives.WriteUInt32LittleEndian(s[8..12], ms);  // file MS
        BinaryPrimitives.WriteUInt32LittleEndian(s[12..16], ls); // file LS
        BinaryPrimitives.WriteUInt32LittleEndian(s[16..20], ms); // product MS
        BinaryPrimitives.WriteUInt32LittleEndian(s[20..24], ls); // product LS
        BinaryPrimitives.WriteUInt32LittleEndian(s[24..28], 0x0000003F); // dwFileFlagsMask
        BinaryPrimitives.WriteUInt32LittleEndian(s[28..32], 0x00000000); // dwFileFlags
        BinaryPrimitives.WriteUInt32LittleEndian(s[32..36], 0x00040004); // dwFileOS (VOS_NT_WINDOWS32)
        BinaryPrimitives.WriteUInt32LittleEndian(s[36..40], 0x00000001); // dwFileType (VFT_APP)
        BinaryPrimitives.WriteUInt32LittleEndian(s[40..44], 0x00000000); // dwFileSubtype
        BinaryPrimitives.WriteUInt32LittleEndian(s[44..48], 0); // dwFileDateMS
        BinaryPrimitives.WriteUInt32LittleEndian(s[48..52], 0); // dwFileDateLS

        byte[] Str(string key, string value) => BuildBlock(key, (ushort)(value.Length + 1), 1,
            Encoding.Unicode.GetBytes(value + "\0"));

        var table = BuildBlock("040904b0", 0, 1, null,
            Str("CompanyName", publisher),
            Str("FileDescription", appName),
            Str("FileVersion", version),
            Str("InternalName", appName),
            Str("LegalCopyright", copyright),
            Str("OriginalFilename", original),
            Str("ProductName", appName),
            Str("ProductVersion", version));

        var stringFileInfo = BuildBlock("StringFileInfo", 0, 1, null, table);
        var translation = BuildBlock("Translation", 4, 0, new byte[] { 0x09, 0x04, 0xB0, 0x04 });
        var varFileInfo = BuildBlock("VarFileInfo", 0, 1, null, translation);

        return BuildBlock("VS_VERSION_INFO", 52, 0, fixedInfo, varFileInfo, stringFileInfo);
    }

    private static uint MakeVersionDword(int high, int low) => ((uint)(high & 0xFFFF) << 16) | (uint)(low & 0xFFFF);

    private static byte[] BuildBlock(string key, ushort valueLength, ushort type, byte[]? value, params byte[][] children)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.Unicode, true);
        w.Write((ushort)0); // wLength placeholder
        w.Write(valueLength);
        w.Write(type);
        w.Write(Encoding.Unicode.GetBytes(key));
        w.Write((ushort)0);
        Pad4(ms);
        if (value is not null)
        {
            w.Write(value);
            Pad4(ms);
        }
        foreach (byte[] child in children)
        {
            w.Write(child);
        }
        while (ms.Length % 4 != 0) w.Write((byte)0);
        byte[] result = ms.ToArray();
        BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(0, 2), (ushort)result.Length);
        return result;
    }

    private static void Pad4(MemoryStream ms)
    {
        while (ms.Length % 4 != 0) ms.WriteByte(0);
    }

    private static string Limit(string value, int max)
    {
        value = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return value.Length <= max ? value : value[..max];
    }

    private static (int, int, int, int) ParseVersion(string version)
    {
        var parts = new int[4];
        string s = (version ?? "").Trim().TrimStart('v', 'V');
        int dash = s.IndexOfAny(new[] { '-', '+', ' ' });
        if (dash >= 0) s = s[..dash];
        string[] segs = s.Split('.');
        for (int i = 0; i < 4 && i < segs.Length; i++)
        {
            int.TryParse(segs[i], out int n);
            parts[i] = Math.Clamp(n, 0, 65535);
        }
        if (parts[0] == 0 && parts[1] == 0 && parts[2] == 0 && parts[3] == 0) parts[0] = 1;
        return (parts[0], parts[1], parts[2], parts[3]);
    }
}
