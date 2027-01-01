using System.IO;
using System.Reflection;

namespace NestPack.Bundle;

/// <summary>Accesses the prebuilt native launcher stub and default icon embedded in the app.</summary>
public static class StubTemplate
{
    private static readonly object Gate = new();
    private static byte[]? _stub;
    private static byte[]? _defaultIcon;

    public static byte[] GetStubBytes()
    {
        lock (Gate)
        {
            return _stub ??= Load("NestPack.stub.exe");
        }
    }

    public static byte[] GetDefaultIconBytes()
    {
        lock (Gate)
        {
            return _defaultIcon ??= Load("NestPack.default.ico");
        }
    }

    private static byte[] Load(string name)
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        if (stream is null) throw new BundlePackException($"内置资源缺失：{name}");
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }
}
