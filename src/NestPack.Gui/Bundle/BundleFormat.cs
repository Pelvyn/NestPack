using System.Text;

namespace NestPack.Bundle;

public enum BundleCompression
{
    None,
    Fast,
    Optimal,
    Smallest,
}

/// <summary>Binary layout shared with the native launcher stub (nestpack_stub.cpp).</summary>
public static class BundleFormat
{
    public const int FooterSize = 96;
    public const int ArchiveHeaderSize = 64;
    public const int ManifestHeaderSize = 48;
    public const int EntryHeaderSize = 48;
    public const uint Version = 1;
    public const long MaxFileSize = 2L * 1024 * 1024 * 1024;
    public const int MaxEntries = 2_000_000;
    public const uint OptionWorkDirAtRoot = 1;

    public const uint AttrReadOnly = 0x1;
    public const uint AttrHidden = 0x2;
    public const uint AttrSystem = 0x4;
    public const uint AttrDirectory = 0x10;
    public const uint AttrArchive = 0x20;
    public const uint AttrNotContentIndexed = 0x2000;
    public const uint AttrMask = AttrReadOnly | AttrHidden | AttrSystem | AttrArchive | AttrNotContentIndexed;

    public static readonly byte[] FooterMagic = Encoding.ASCII.GetBytes("NESTPKF1");
    public static readonly byte[] ArchiveMagic = Encoding.ASCII.GetBytes("NESTPK01");
    public static readonly byte[] ManifestMagic = Encoding.ASCII.GetBytes("NESTMAN1");
}

public sealed class BundlePackException : Exception
{
    public BundlePackException(string message) : base(message) { }
    public BundlePackException(string message, Exception inner) : base(message, inner) { }
}
