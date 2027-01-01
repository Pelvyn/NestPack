using System.Buffers.Binary;
using System.IO;

namespace NestPack.Bundle;

public sealed record IconFrame(
    byte Width,
    byte Height,
    byte ColorCount,
    byte Reserved,
    ushort Planes,
    ushort BitCount,
    byte[] Data)
{
    public int PixelWidth => Width == 0 ? 256 : Width;
    public int PixelHeight => Height == 0 ? 256 : Height;
}

/// <summary>Reads .ico files into frames and writes frames back out as .ico data.</summary>
public static class IconCodec
{
    private const int MaxFrames = 64;
    private const int MaxTotalBytes = 64 * 1024 * 1024;

    public static bool TryParseIco(byte[]? ico, out List<IconFrame> frames, out string? error)
    {
        frames = new List<IconFrame>();
        error = null;
        if (ico is null || ico.Length < 6)
        {
            error = "图标文件为空或格式不正确。";
            return false;
        }

        ushort reserved = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(0, 2));
        ushort type = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2, 2));
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4, 2));
        if (reserved != 0 || type != 1 || count == 0 || count > MaxFrames)
        {
            error = "仅支持包含 1–64 个图像的标准 Windows .ico 图标。";
            return false;
        }

        int dirSize = 6 + count * 16;
        if (ico.Length < dirSize)
        {
            error = "图标目录不完整。";
            return false;
        }

        long total = 0;
        for (int i = 0; i < count; i++)
        {
            int p = 6 + i * 16;
            byte w = ico[p];
            byte h = ico[p + 1];
            byte colors = ico[p + 2];
            byte res = ico[p + 3];
            ushort planes = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(p + 4, 2));
            ushort bitCount = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(p + 6, 2));
            uint size = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(p + 8, 4));
            uint offset = BinaryPrimitives.ReadUInt32LittleEndian(ico.AsSpan(p + 12, 4));
            if (size == 0 || size > MaxTotalBytes || offset > (uint)ico.Length || size > (uint)ico.Length - offset)
            {
                error = "图标帧数据越界或为空。";
                return false;
            }
            total += size;
            if (total > MaxTotalBytes)
            {
                error = "图标文件过大。";
                return false;
            }
            var data = new byte[size];
            Buffer.BlockCopy(ico, (int)offset, data, 0, (int)size);
            frames.Add(new IconFrame(w, h, colors, res, planes == 0 ? (ushort)1 : planes, bitCount, data));
        }

        return true;
    }

    public static byte[] BuildIco(IReadOnlyList<IconFrame> frames)
    {
        if (frames.Count == 0) throw new ArgumentException("At least one icon frame is required.", nameof(frames));
        if (frames.Count > MaxFrames) throw new ArgumentException("Too many icon frames.", nameof(frames));

        int dirSize = 6 + frames.Count * 16;
        int totalSize = dirSize + frames.Sum(f => f.Data.Length);
        var output = new byte[totalSize];
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(0, 2), 0);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(2, 2), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(4, 2), (ushort)frames.Count);

        int dataOffset = dirSize;
        for (int i = 0; i < frames.Count; i++)
        {
            var frame = frames[i];
            int p = 6 + i * 16;
            output[p] = frame.Width;
            output[p + 1] = frame.Height;
            output[p + 2] = frame.ColorCount;
            output[p + 3] = frame.Reserved;
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(p + 4, 2), frame.Planes);
            BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(p + 6, 2), frame.BitCount);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(p + 8, 4), (uint)frame.Data.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(p + 12, 4), (uint)dataOffset);
            Buffer.BlockCopy(frame.Data, 0, output, dataOffset, frame.Data.Length);
            dataOffset += frame.Data.Length;
        }

        return output;
    }

    /// <summary>Builds an RT_GROUP_ICON resource. Icon resource IDs are assigned 1..N in frame order.</summary>
    public static byte[] BuildGroupResource(IReadOnlyList<IconFrame> frames, ushort firstId = 1)
    {
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write((ushort)0);
        w.Write((ushort)1);
        w.Write((ushort)frames.Count);
        for (int i = 0; i < frames.Count; i++)
        {
            var f = frames[i];
            w.Write(f.Width);
            w.Write(f.Height);
            w.Write(f.ColorCount);
            w.Write(f.Reserved);
            w.Write(f.Planes);
            w.Write(f.BitCount);
            w.Write((uint)f.Data.Length);
            w.Write((ushort)(firstId + i));
        }
        return ms.ToArray();
    }
}
