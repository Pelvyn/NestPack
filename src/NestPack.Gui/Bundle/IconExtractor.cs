using System.IO;
using System.Runtime.InteropServices;

namespace NestPack.Bundle;

/// <summary>Extracts the primary icon group (RT_GROUP_ICON) from a PE executable as .ico bytes.</summary>
public static class IconExtractor
{
    private const uint LoadLibraryAsImageResource = 0x00000020;
    private const int RtIcon = 3;
    private const int RtGroupIcon = 14;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryExW(string lpLibFileName, IntPtr hFile, uint dwFlags);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FreeLibrary(IntPtr hModule);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr FindResourceW(IntPtr hModule, IntPtr lpName, IntPtr lpType);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LoadResource(IntPtr hModule, IntPtr hResInfo);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LockResource(IntPtr hResData);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint SizeofResource(IntPtr hModule, IntPtr hResInfo);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumResourceNamesW(IntPtr hModule, IntPtr lpszType, EnumResNameProc lpEnumFunc, IntPtr lParam);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool EnumResNameProc(IntPtr hModule, IntPtr lpszType, IntPtr lpszName, IntPtr lParam);

    /// <summary>Returns icon bytes for the executable, or null when it has no usable icon.</summary>
    public static byte[]? TryExtractIco(string exePath)
    {
        try
        {
            if (!File.Exists(exePath)) return null;
            IntPtr hMod = LoadLibraryExW(exePath, IntPtr.Zero, LoadLibraryAsImageResource);
            if (hMod == IntPtr.Zero) return null;
            try
            {
                var candidates = new List<(bool IsId, int Id, IntPtr Raw)>();
                EnumResourceNamesW(hMod, (IntPtr)RtGroupIcon, (_, _, name, _) =>
                {
                    if (name == IntPtr.Zero) return true;
                    long v = name.ToInt64();
                    bool isId = (v >> 16) == 0;
                    candidates.Add((isId, (int)(v & 0xFFFF), name));
                    return true;
                }, IntPtr.Zero);

                foreach (var candidate in candidates
                             .OrderBy(c => c.IsId ? 0 : 1)
                             .ThenBy(c => c.Id))
                {
                    IntPtr namePtr = candidate.IsId ? new IntPtr(candidate.Id) : candidate.Raw;
                    var ico = ReadGroup(hMod, namePtr);
                    if (ico is not null) return ico;
                }
                return null;
            }
            finally
            {
                FreeLibrary(hMod);
            }
        }
        catch
        {
            return null;
        }
    }

    private static byte[]? ReadGroup(IntPtr hMod, IntPtr groupName)
    {
        IntPtr hGroup = FindResourceW(hMod, groupName, (IntPtr)RtGroupIcon);
        if (hGroup == IntPtr.Zero) return null;
        uint groupSize = SizeofResource(hMod, hGroup);
        if (groupSize < 6 || groupSize > 1024 * 1024) return null;
        byte[] group = ReadResourceBytes(hMod, hGroup, (int)groupSize);
        int count = group[4] | (group[5] << 8);
        if (count <= 0 || count > 64 || group.Length < 6 + count * 14) return null;

        var frames = new List<IconFrame>(count);
        for (int i = 0; i < count; i++)
        {
            int p = 6 + i * 14;
            byte width = group[p];
            byte height = group[p + 1];
            byte colors = group[p + 2];
            byte reserved = group[p + 3];
            ushort planes = (ushort)(group[p + 4] | (group[p + 5] << 8));
            ushort bitCount = (ushort)(group[p + 6] | (group[p + 7] << 8));
            ushort iconId = (ushort)(group[p + 12] | (group[p + 13] << 8));

            IntPtr hIcon = FindResourceW(hMod, (IntPtr)iconId, (IntPtr)RtIcon);
            if (hIcon == IntPtr.Zero) return null;
            uint iconSize = SizeofResource(hMod, hIcon);
            if (iconSize == 0 || iconSize > 32 * 1024 * 1024) return null;
            byte[] data = ReadResourceBytes(hMod, hIcon, (int)iconSize);
            frames.Add(new IconFrame(width, height, colors, reserved, planes == 0 ? (ushort)1 : planes, bitCount, data));
        }

        // Put the largest frames first; the UI preview uses the first frame.
        var ordered = frames
            .OrderByDescending(f => f.PixelWidth)
            .ThenByDescending(f => f.PixelHeight)
            .ThenByDescending(f => f.BitCount)
            .ToList();
        return IconCodec.BuildIco(ordered);
    }

    private static byte[] ReadResourceBytes(IntPtr hMod, IntPtr hRes, int size)
    {
        IntPtr hData = LoadResource(hMod, hRes);
        if (hData == IntPtr.Zero) throw new InvalidOperationException("LoadResource failed.");
        IntPtr p = LockResource(hData);
        if (p == IntPtr.Zero) throw new InvalidOperationException("LockResource failed.");
        var data = new byte[size];
        Marshal.Copy(p, data, 0, size);
        return data;
    }
}
