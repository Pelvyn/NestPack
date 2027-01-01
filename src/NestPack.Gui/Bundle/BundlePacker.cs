using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace NestPack.Bundle;

public enum BundleStage
{
    Preparing,
    Packing,
    Finalizing,
    Completed,
}

public sealed record BundleProgress(
    BundleStage Stage,
    double Fraction,
    long BytesDone,
    long BytesTotal,
    int FilesDone,
    int FilesTotal,
    string CurrentItem);

public sealed class BundlePackOptions
{
    public required string SourceFolder { get; init; }
    public required string MainExeRelativePath { get; init; }
    public required string OutputPath { get; init; }
    public string AppName { get; init; } = "";
    public string AppVersion { get; init; } = "1.0.0";
    public string Publisher { get; init; } = "";
    public BundleCompression Compression { get; init; } = BundleCompression.Optimal;
    public byte[]? CustomIconBytes { get; init; }
    public bool WorkDirAtRoot { get; init; }
}

public sealed class BundlePackResult
{
    public required string OutputPath { get; init; }
    public long FileSize { get; init; }
    public long SourceSize { get; init; }
    public int FileCount { get; init; }
    public int FolderCount { get; init; }
    public TimeSpan Duration { get; init; }
    public required string Sha256Hex { get; init; }
    public required string IconSource { get; init; }
    public long StubSize { get; init; }
    public long ArchiveSize { get; init; }
    public BundleCompression Compression { get; init; }
}

/// <summary>
/// Builds a self-contained NestPack executable: native stub + resource patch + payload archive + footer.
/// </summary>
public static class BundlePacker
{
    private sealed class SourceEntry
    {
        public required string RelPath { get; init; }
        public required string FullPath { get; init; }
        public bool IsDirectory { get; init; }
        public long Size { get; init; }
        public long LastWriteFileTime { get; init; }
        public uint Attributes { get; init; }
    }

    private sealed class ManifestEntry
    {
        public byte Type { get; init; }
        public byte Flags { get; set; }
        public uint Crc { get; set; }
        public ulong Offset { get; init; }
        public ulong Size { get; init; }
        public ulong CompressedSize { get; set; }
        public ulong LastWrite { get; init; }
        public uint Attributes { get; init; }
        public required string Path { get; init; }
        public required byte[] PathBytes { get; init; }
    }

    public static Task<BundlePackResult> PackAsync(
        BundlePackOptions options,
        IProgress<BundleProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => Pack(options, progress, cancellationToken), cancellationToken);
    }

    public static BundlePackResult Pack(
        BundlePackOptions options,
        IProgress<BundleProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var swTotal = Stopwatch.StartNew();
        string? tempPath = null;
        try
        {
            progress?.Report(new BundleProgress(BundleStage.Preparing, 0, 0, 0, 0, 0, ""));
            cancellationToken.ThrowIfCancellationRequested();

            // ---------- Validate options ----------
            string sourceRoot = NormalizeDirectory(options.SourceFolder);
            if (!Directory.Exists(sourceRoot))
                throw new BundlePackException("找不到应用文件夹：" + options.SourceFolder);

            string? mainRelOption = NormalizeRelativeInput(options.MainExeRelativePath);
            if (string.IsNullOrEmpty(mainRelOption))
                throw new BundlePackException("请选择要启动的主程序（.exe）。");

            string outputPath = Path.GetFullPath(options.OutputPath.Trim().Trim('"'));
            if (string.IsNullOrEmpty(Path.GetFileName(outputPath)))
                throw new BundlePackException("输出路径无效，请指定一个 .exe 文件。");
            if (!outputPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                outputPath += ".exe";
            string outputDir = Path.GetDirectoryName(outputPath) ?? throw new BundlePackException("输出路径无效。");
            Directory.CreateDirectory(outputDir);

            string appName = SanitizeSingleLine(options.AppName);
            string appVersion = SanitizeSingleLine(options.AppVersion);
            if (appVersion.Length > 64) appVersion = appVersion[..64];
            if (appVersion.Length == 0) appVersion = "1.0.0";
            string publisher = SanitizeSingleLine(options.Publisher);
            if (publisher.Length > 180) publisher = publisher[..180];

            // ---------- Enumerate source folder ----------
            var all = new List<SourceEntry>();
            WalkFolder(sourceRoot, "", outputPath, all, cancellationToken);
            all.Sort((a, b) =>
            {
                int c = StringComparer.OrdinalIgnoreCase.Compare(a.RelPath, b.RelPath);
                return c != 0 ? c : StringComparer.Ordinal.Compare(a.RelPath, b.RelPath);
            });

            var files = all.Where(e => !e.IsDirectory).ToList();
            if (files.Count == 0)
                throw new BundlePackException("这个文件夹里没有可打包的文件。");
            if (all.Count > BundleFormat.MaxEntries)
                throw new BundlePackException($"文件数量超过上限（{BundleFormat.MaxEntries:N0} 项），无法打包。");

            SourceEntry? mainEntry = files.FirstOrDefault(f =>
                string.Equals(f.RelPath, mainRelOption, StringComparison.OrdinalIgnoreCase));
            if (mainEntry is null)
                throw new BundlePackException("所选的主程序不在应用文件夹中：" + mainRelOption);
            if (mainEntry.Size > BundleFormat.MaxFileSize)
                throw new BundlePackException("主程序超过 2 GB 的单文件限制。");

            if (string.IsNullOrEmpty(appName)) appName = Path.GetFileNameWithoutExtension(mainEntry.RelPath);
            if (appName.Length > 80) appName = appName[..80];
            if (appName.Length == 0) appName = "Application";

            string mainExe = mainEntry.RelPath;
            int fileCount = files.Count;
            int folderCount = all.Count - fileCount;
            long totalBytes = files.Sum(f => f.Size);

            // ---------- Icon + stub ----------
            byte[] iconBytes;
            string iconSource;
            if (options.CustomIconBytes is { Length: > 0 })
            {
                if (!IconCodec.TryParseIco(options.CustomIconBytes, out _, out string? iconError))
                    throw new BundlePackException("自定义图标无效：" + iconError);
                iconBytes = options.CustomIconBytes;
                iconSource = "自定义图标";
            }
            else
            {
                byte[]? extracted = IconExtractor.TryExtractIco(mainEntry.FullPath);
                if (extracted is not null && IconCodec.TryParseIco(extracted, out _, out _))
                {
                    iconBytes = extracted;
                    iconSource = "应用图标";
                }
                else
                {
                    iconBytes = StubTemplate.GetDefaultIconBytes();
                    iconSource = "NestPack 默认图标";
                }
            }

            tempPath = Path.Combine(outputDir, "." + Path.GetFileName(outputPath) + "." +
                                               Guid.NewGuid().ToString("N")[..8] + ".nestpack.tmp");
            File.WriteAllBytes(tempPath, StubTemplate.GetStubBytes());

            string copyright = "Copyright © " + DateTime.Now.Year + " " +
                               (publisher.Length > 0 ? publisher : appName);
            StubResourcePatcher.Patch(tempPath, iconBytes, new VersionInfoData
            {
                AppName = appName,
                AppVersion = appVersion,
                Publisher = publisher,
                OriginalFileName = Path.GetFileName(outputPath),
                LegalCopyright = copyright,
            });

            cancellationToken.ThrowIfCancellationRequested();

            // ---------- Write archive ----------
            var manifestEntries = new List<ManifestEntry>(all.Count);
            string shaHex;
            long stubSize;
            long archiveSize;
            byte[] sha;

            using (var fs = new FileStream(tempPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None,
                       1 << 20, FileOptions.SequentialScan))
            {
                stubSize = fs.Length;
                long archiveBase = stubSize;
                fs.Position = archiveBase;
                fs.Write(new byte[BundleFormat.ArchiveHeaderSize]);

                byte[] buffer = new byte[1 << 20];
                long completedBytes = 0;
                long maxReported = 0;
                int filesDone = 0;
                var swReport = Stopwatch.StartNew();

                void ReportPacking(long currentFileBytes, string item, bool force)
                {
                    long value = Math.Min(totalBytes, completedBytes + Math.Max(0, currentFileBytes));
                    if (value < maxReported) value = maxReported;
                    if (!force && swReport.ElapsedMilliseconds < 45) return;
                    swReport.Restart();
                    maxReported = value;
                    double frac = totalBytes > 0 ? (double)value / totalBytes : 1.0;
                    progress?.Report(new BundleProgress(BundleStage.Packing, Math.Clamp(frac, 0, 1), value,
                        totalBytes, filesDone, fileCount, item));
                }

                foreach (SourceEntry entry in all)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    byte[] pathBytes = Encoding.UTF8.GetBytes(entry.RelPath);
                    if (pathBytes.Length > ushort.MaxValue)
                        throw new BundlePackException("文件路径过长，无法打包：" + entry.RelPath);

                    if (entry.IsDirectory)
                    {
                        manifestEntries.Add(new ManifestEntry
                        {
                            Type = 1,
                            Flags = 0,
                            Crc = 0,
                            Offset = 0,
                            Size = 0,
                            CompressedSize = 0,
                            LastWrite = 0,
                            Attributes = 0,
                            Path = entry.RelPath,
                            PathBytes = pathBytes,
                        });
                        continue;
                    }

                    long dataStart = fs.Position;
                    ulong relOffset = (ulong)(dataStart - archiveBase);
                    ulong storedCompressed;
                    byte storedFlags;
                    Crc32 crc;

                    if (options.Compression == BundleCompression.None || entry.Size == 0)
                    {
                        crc = CopyRaw(fs, entry, buffer, ReportPacking, cancellationToken);
                        storedCompressed = (ulong)entry.Size;
                        storedFlags = 0;
                    }
                    else
                    {
                        var crcAttempt = new Crc32();
                        var level = options.Compression switch
                        {
                            BundleCompression.Fast => CompressionLevel.Fastest,
                            BundleCompression.Smallest => CompressionLevel.SmallestSize,
                            _ => CompressionLevel.Optimal,
                        };
                        long readTotal = 0;
                        long current = 0;
                        using (var src = OpenSource(entry.FullPath))
                        using (var deflate = new DeflateStream(fs, level, leaveOpen: true))
                        {
                            int read;
                            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                deflate.Write(buffer, 0, read);
                                crcAttempt.Append(buffer.AsSpan(0, read));
                                readTotal += read;
                                current += read;
                                ReportPacking(current, entry.RelPath, false);
                            }
                        }
                        if (readTotal != entry.Size)
                            throw new BundlePackException("文件在打包过程中发生变化，请重试：" + entry.RelPath);

                        long compressedSize = fs.Position - dataStart;
                        if (compressedSize >= entry.Size)
                        {
                            // Deflate did not help: roll back and store the raw bytes instead.
                            fs.Position = dataStart;
                            fs.SetLength(dataStart);
                            crc = CopyRaw(fs, entry, buffer, ReportPacking, cancellationToken);
                            storedCompressed = (ulong)entry.Size;
                            storedFlags = 0;
                        }
                        else
                        {
                            crc = crcAttempt;
                            storedCompressed = (ulong)compressedSize;
                            storedFlags = 1;
                        }
                    }

                    manifestEntries.Add(new ManifestEntry
                    {
                        Type = 0,
                        Flags = storedFlags,
                        Crc = crc.Value,
                        Offset = relOffset,
                        Size = (ulong)entry.Size,
                        CompressedSize = storedCompressed,
                        LastWrite = (ulong)entry.LastWriteFileTime,
                        Attributes = entry.Attributes & BundleFormat.AttrMask,
                        Path = entry.RelPath,
                        PathBytes = pathBytes,
                    });

                    completedBytes += entry.Size;
                    filesDone++;
                    ReportPacking(0, entry.RelPath, true);
                }

                // ---------- Manifest ----------
                progress?.Report(new BundleProgress(BundleStage.Finalizing, 1.0, totalBytes, totalBytes,
                    fileCount, fileCount, ""));
                ManifestEntry[] orderedManifest = manifestEntries.OrderBy(m => m.Path, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(m => m.Path, StringComparer.Ordinal).ToArray();
                // Keep the original sorted order (all + manifestEntries share it); re-sorting must preserve offsets only.
                // Offsets are stored in the manifest entries, so ordering is independent of data layout.
                byte[] manifest = BuildManifest(appName, mainExe, appVersion, options.WorkDirAtRoot, totalBytes,
                    orderedManifest, fileCount);
                long manifestOffset = fs.Position - archiveBase;
                fs.Write(manifest);

                archiveSize = fs.Position - archiveBase;

                // ---------- Archive header ----------
                var header = new byte[BundleFormat.ArchiveHeaderSize];
                BundleFormat.ArchiveMagic.CopyTo(header, 0);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(8, 4), BundleFormat.Version);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(12, 4), 0);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(16, 4), (uint)orderedManifest.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(20, 4), 0);
                BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(24, 8), (ulong)manifestOffset);
                BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(32, 8), (ulong)manifest.Length);
                BinaryPrimitives.WriteUInt64LittleEndian(header.AsSpan(40, 8), (ulong)archiveSize);
                fs.Position = archiveBase;
                fs.Write(header);
                fs.Flush();

                // ---------- SHA-256 over the archive ----------
                using (var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    fs.Position = archiveBase;
                    long remaining = archiveSize;
                    while (remaining > 0)
                    {
                        int want = (int)Math.Min(buffer.Length, remaining);
                        int got = fs.Read(buffer, 0, want);
                        if (got <= 0) throw new IOException("Unexpected end of temporary file while hashing.");
                        hash.AppendData(buffer, 0, got);
                        remaining -= got;
                    }
                    sha = hash.GetHashAndReset();
                }
                shaHex = Convert.ToHexString(sha).ToLowerInvariant();

                // ---------- Footer ----------
                fs.Position = archiveBase + archiveSize;
                long totalSize = stubSize + archiveSize + BundleFormat.FooterSize;
                var footer = new byte[BundleFormat.FooterSize];
                BundleFormat.FooterMagic.CopyTo(footer, 0);
                BinaryPrimitives.WriteUInt32LittleEndian(footer.AsSpan(8, 4), BundleFormat.Version);
                BinaryPrimitives.WriteUInt32LittleEndian(footer.AsSpan(12, 4), 0);
                BinaryPrimitives.WriteUInt64LittleEndian(footer.AsSpan(16, 8), (ulong)stubSize);
                BinaryPrimitives.WriteUInt64LittleEndian(footer.AsSpan(24, 8), (ulong)archiveSize);
                BinaryPrimitives.WriteUInt64LittleEndian(footer.AsSpan(32, 8), (ulong)totalSize);
                sha.CopyTo(footer, 40);
                fs.Write(footer);
                fs.Flush(true);
            }

            cancellationToken.ThrowIfCancellationRequested();
            File.Move(tempPath, outputPath, true);
            tempPath = null;

            var result = new BundlePackResult
            {
                OutputPath = outputPath,
                FileSize = new FileInfo(outputPath).Length,
                SourceSize = totalBytes,
                FileCount = fileCount,
                FolderCount = folderCount,
                Duration = swTotal.Elapsed,
                Sha256Hex = shaHex,
                IconSource = iconSource,
                StubSize = stubSize,
                ArchiveSize = archiveSize,
                Compression = options.Compression,
            };
            progress?.Report(new BundleProgress(BundleStage.Completed, 1.0, totalBytes, totalBytes,
                fileCount, fileCount, ""));
            return result;
        }
        catch (BundlePackException)
        {
            TryDelete(tempPath);
            throw;
        }
        catch (OperationCanceledException)
        {
            TryDelete(tempPath);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            TryDelete(tempPath);
            throw new BundlePackException("没有权限写入输出位置，请换一个文件夹或以管理员身份重试。", ex);
        }
        catch (IOException ex)
        {
            TryDelete(tempPath);
            throw new BundlePackException("写入文件失败，输出文件可能正被占用或磁盘空间不足：" + ex.Message, ex);
        }
        catch (Exception ex) when (ex is not BundlePackException)
        {
            TryDelete(tempPath);
            throw new BundlePackException("打包失败：" + ex.Message, ex);
        }
    }

    private delegate void PackingReporter(long currentFileBytes, string item, bool force);

    private static Crc32 CopyRaw(FileStream destination, SourceEntry entry, byte[] buffer,
        PackingReporter reporter, CancellationToken ct)
    {
        var crc = new Crc32();
        var src = OpenSource(entry.FullPath);
        try
        {
            long readTotal = 0;
            int read;
            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                destination.Write(buffer, 0, read);
                crc.Append(buffer.AsSpan(0, read));
                readTotal += read;
                reporter(readTotal, entry.RelPath, false);
            }
            if (readTotal != entry.Size)
                throw new BundlePackException("文件在打包过程中发生变化，请重试：" + entry.RelPath);
        }
        finally
        {
            src.Dispose();
        }
        return crc;
    }

    private static FileStream OpenSource(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20, FileOptions.SequentialScan);

    private static byte[] BuildManifest(string appName, string mainExe, string appVersion, bool workDirAtRoot,
        long totalBytes, IReadOnlyList<ManifestEntry> entries, int fileCount)
    {
        byte[] nameBytes = Encoding.UTF8.GetBytes(appName);
        byte[] exeBytes = Encoding.UTF8.GetBytes(mainExe);
        byte[] verBytes = Encoding.UTF8.GetBytes(appVersion);

        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms, Encoding.UTF8, true);
        w.Write(BundleFormat.ManifestMagic);
        w.Write(BundleFormat.Version);
        w.Write((uint)entries.Count);
        w.Write((uint)nameBytes.Length);
        w.Write((uint)exeBytes.Length);
        w.Write((uint)verBytes.Length);
        w.Write(workDirAtRoot ? BundleFormat.OptionWorkDirAtRoot : 0u);
        w.Write((ulong)totalBytes);
        w.Write(0UL); // reserved
        w.Write(nameBytes);
        w.Write(exeBytes);
        w.Write(verBytes);

        foreach (ManifestEntry e in entries)
        {
            w.Write(e.Type);
            w.Write(e.Flags);
            w.Write((ushort)0);
            w.Write(e.Crc);
            w.Write(e.Offset);
            w.Write(e.Size);
            w.Write(e.CompressedSize);
            w.Write(e.LastWrite);
            w.Write(e.Attributes);
            w.Write((ushort)e.PathBytes.Length);
            w.Write((ushort)0);
            w.Write(e.PathBytes);
        }
        w.Flush();
        return ms.ToArray();
    }

    private static void WalkFolder(string dir, string relPrefix, string outputFullPath, List<SourceEntry> entries,
        CancellationToken ct)
    {
        DirectoryInfo info;
        try
        {
            info = new DirectoryInfo(dir);
        }
        catch (Exception ex)
        {
            throw new BundlePackException("无法读取文件夹：" + dir + "（" + ex.Message + "）", ex);
        }

        IEnumerable<FileSystemInfo> children;
        try
        {
            children = info.EnumerateFileSystemInfos();
        }
        catch (Exception ex)
        {
            throw new BundlePackException("无法读取文件夹内容：" + dir + "（" + ex.Message + "）", ex);
        }

        var list = new List<FileSystemInfo>();
        try
        {
            foreach (var child in children)
            {
                ct.ThrowIfCancellationRequested();
                // Skip symlinks, junctions and other reparse points to avoid loops and unexpected inclusion.
                if ((child.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                list.Add(child);
            }
        }
        catch (BundlePackException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new BundlePackException("读取文件夹时出错：" + dir + "（" + ex.Message + "）", ex);
        }

        foreach (var child in list)
        {
            ct.ThrowIfCancellationRequested();
            string rel = string.IsNullOrEmpty(relPrefix) ? child.Name : relPrefix + "\\" + child.Name;
            if (child is DirectoryInfo d)
            {
                entries.Add(new SourceEntry
                {
                    RelPath = rel,
                    FullPath = d.FullName,
                    IsDirectory = true,
                });
                WalkFolder(d.FullName, rel, outputFullPath, entries, ct);
            }
            else if (child is FileInfo f)
            {
                if (string.Equals(f.FullName, outputFullPath, StringComparison.OrdinalIgnoreCase)) continue;
                long length;
                DateTime lastWrite;
                try
                {
                    length = f.Length;
                    lastWrite = f.LastWriteTimeUtc;
                }
                catch (Exception ex)
                {
                    throw new BundlePackException("无法读取文件信息：" + rel + "（" + ex.Message + "）", ex);
                }
                if (length > BundleFormat.MaxFileSize)
                    throw new BundlePackException("文件超过 2 GB 的单文件限制：" + rel);
                entries.Add(new SourceEntry
                {
                    RelPath = rel,
                    FullPath = f.FullName,
                    IsDirectory = false,
                    Size = length,
                    LastWriteFileTime = lastWrite.ToFileTimeUtc(),
                    Attributes = (uint)f.Attributes & BundleFormat.AttrMask,
                });
            }
        }
    }

    private static string NormalizeDirectory(string path)
    {
        string full = Path.GetFullPath(path.Trim().Trim('"'));
        string root = Path.GetPathRoot(full) ?? "";
        if (string.Equals(full, root, StringComparison.OrdinalIgnoreCase)) return full;
        return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    private static string? NormalizeRelativeInput(string? rel)
    {
        if (string.IsNullOrWhiteSpace(rel)) return null;
        string s = rel.Trim().Replace('/', '\\');
        while (s.StartsWith(".\\", StringComparison.Ordinal)) s = s[2..];
        s = s.TrimStart('\\');
        if (s.Length == 0 || Path.IsPathRooted(s)) return null;
        string[] parts = s.Split('\\');
        if (parts.Any(p => p.Length == 0 || p == "." || p == ".." || p.Contains(':'))) return null;
        return string.Join('\\', parts);
    }

    private static string SanitizeSingleLine(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        var sb = new StringBuilder(value.Length);
        foreach (char c in value)
        {
            sb.Append(char.IsControl(c) ? ' ' : c);
        }
        return sb.ToString().Trim();
    }

    private static void TryDelete(string? path)
    {
        try
        {
            if (path is not null && File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // Best-effort cleanup of our temp file.
        }
    }
}
