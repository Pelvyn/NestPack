using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NestPack.Bundle;

/// <summary>Adds the application icon and version resource to a copy of the native stub.</summary>
public static class StubResourcePatcher
{
    private const int RtIcon = 3;
    private const int RtGroupIcon = 14;
    private const int RtVersion = 16;
    private const ushort EnUs = 0x0409;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr BeginUpdateResourceW(string pFileName, [MarshalAs(UnmanagedType.Bool)] bool bDeleteExistingResources);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UpdateResourceW(IntPtr hUpdate, IntPtr lpType, IntPtr lpName, ushort wLanguage,
        byte[]? lpData, uint cbData);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EndUpdateResourceW(IntPtr hUpdate, [MarshalAs(UnmanagedType.Bool)] bool fDiscard);

    public static void Patch(string filePath, byte[] icoBytes, VersionInfoData versionInfo)
    {
        if (!IconCodec.TryParseIco(icoBytes, out var frames, out string? error))
        {
            throw new BundlePackException(error ?? "图标无效。");
        }
        byte[] group = IconCodec.BuildGroupResource(frames, 1);
        byte[] version = VersionInfoBuilder.Build(versionInfo);

        IntPtr hUpdate = BeginUpdateResourceW(filePath, false);
        if (hUpdate == IntPtr.Zero)
        {
            throw new BundlePackException("无法初始化可执行文件资源更新：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
        }

        bool finished = false;
        try
        {
            for (int i = 0; i < frames.Count; i++)
            {
                byte[] data = frames[i].Data;
                if (!UpdateResourceW(hUpdate, (IntPtr)RtIcon, (IntPtr)(i + 1), EnUs, data, (uint)data.Length))
                {
                    throw new BundlePackException("写入图标资源失败：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
                }
            }
            if (!UpdateResourceW(hUpdate, (IntPtr)RtGroupIcon, (IntPtr)1, EnUs, group, (uint)group.Length))
            {
                throw new BundlePackException("写入图标组失败：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
            }
            if (!UpdateResourceW(hUpdate, (IntPtr)RtVersion, (IntPtr)1, EnUs, version, (uint)version.Length))
            {
                throw new BundlePackException("写入版本信息失败：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
            }

            finished = true;
            if (!EndUpdateResourceW(hUpdate, false))
            {
                throw new BundlePackException("保存程序资源失败：" + new Win32Exception(Marshal.GetLastWin32Error()).Message);
            }
        }
        finally
        {
            if (!finished)
            {
                EndUpdateResourceW(hUpdate, true);
            }
        }
    }
}
