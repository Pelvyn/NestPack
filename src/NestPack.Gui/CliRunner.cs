using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using NestPack.Bundle;

namespace NestPack;

/// <summary>Headless command-line packer for automation and CI.</summary>
public static class CliRunner
{
    private const int AttachParentProcess = -1;

    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);

    public static int Run(string[] args)
    {
        try
        {
            AttachConsole(AttachParentProcess);
            Console.OutputEncoding = System.Text.Encoding.UTF8;
        }
        catch
        {
            // No parent console (for example, launched from Explorer); Console streams simply discard output.
        }

        try
        {
            if (args.Length == 0 || args[0] is "-h" or "--help" or "/?")
            {
                PrintUsage();
                return 0;
            }
            if (!args[0].Equals("pack", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine("Unknown command: " + args[0]);
                PrintUsage();
                return 1;
            }
            return RunPack(args.Skip(1).ToArray());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Fatal: " + ex.Message);
            return 2;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("NestPack " + GetVersion() + " — single-file application packer");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  NestPack.exe pack <source-folder> -o <output.exe> [options]");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  -o, --output <file>       Output bundle executable (required)");
        Console.WriteLine("      --exe <relative>      Main executable relative to the source folder");
        Console.WriteLine("                            (default: largest .exe in the folder root)");
        Console.WriteLine("      --name <name>         Application display name (default: main exe name)");
        Console.WriteLine("      --version <version>   Application version (default: main exe version or 1.0.0)");
        Console.WriteLine("      --publisher <name>    Publisher written into version info");
        Console.WriteLine("      --compress <mode>     none | fast | optimal (default) | smallest");
        Console.WriteLine("      --icon <file.ico>     Custom icon (default: extracted from main exe)");
        Console.WriteLine("      --workdir-root        Use the bundle root as the app working directory");
        Console.WriteLine("      --quiet               Only print the final result");
        Console.WriteLine("  -h, --help                Show this help");
        Console.WriteLine();
        Console.WriteLine("Note: the generated EXE prepares its cache once at first launch, then starts directly.");
    }

    private static string? GetArg(string[] args, ref int i)
    {
        if (i + 1 >= args.Length) throw new ArgumentException("Missing value for " + args[i]);
        i++;
        return args[i];
    }

    private static int RunPack(string[] args)
    {
        string? source = null, output = null, mainExe = null, name = null, version = null, publisher = null;
        string compressionArg = "optimal";
        string? iconPath = null;
        bool workDirRoot = false, quiet = false;

        for (int i = 0; i < args.Length; i++)
        {
            string a = args[i];
            switch (a)
            {
                case "-o":
                case "--output":
                    output = GetArg(args, ref i);
                    break;
                case "--exe":
                    mainExe = GetArg(args, ref i);
                    break;
                case "--name":
                    name = GetArg(args, ref i);
                    break;
                case "--version":
                    version = GetArg(args, ref i);
                    break;
                case "--publisher":
                    publisher = GetArg(args, ref i);
                    break;
                case "--compress":
                    compressionArg = (GetArg(args, ref i) ?? "").ToLowerInvariant();
                    break;
                case "--icon":
                    iconPath = GetArg(args, ref i);
                    break;
                case "--workdir-root":
                    workDirRoot = true;
                    break;
                case "--quiet":
                    quiet = true;
                    break;
                default:
                    if (a.StartsWith("-", StringComparison.Ordinal))
                        throw new ArgumentException("Unknown option: " + a);
                    if (source is not null)
                        throw new ArgumentException("Unexpected extra argument: " + a);
                    source = a;
                    break;
            }
        }

        if (string.IsNullOrWhiteSpace(source) || string.IsNullOrWhiteSpace(output))
            throw new ArgumentException("Both <source-folder> and -o <output.exe> are required.");
        if (!Directory.Exists(source))
            throw new ArgumentException("Source folder not found: " + source);

        BundleCompression compression = compressionArg switch
        {
            "none" => BundleCompression.None,
            "fast" => BundleCompression.Fast,
            "optimal" => BundleCompression.Optimal,
            "smallest" => BundleCompression.Smallest,
            _ => throw new ArgumentException("--compress must be one of: none, fast, optimal, smallest"),
        };

        string sourceRoot = Path.GetFullPath(source);
        if (string.IsNullOrWhiteSpace(mainExe))
        {
            mainExe = PickDefaultMainExe(sourceRoot);
            if (mainExe is null) throw new ArgumentException("No .exe found in the source folder. Use --exe to specify one.");
        }
        string mainFull = Path.GetFullPath(Path.Combine(sourceRoot, mainExe.Replace('\\', Path.DirectorySeparatorChar)));
        if (!File.Exists(mainFull)) throw new ArgumentException("Main executable not found: " + mainExe);

        if (string.IsNullOrWhiteSpace(name)) name = Path.GetFileNameWithoutExtension(mainFull);
        if (string.IsNullOrWhiteSpace(version))
        {
            version = "1.0.0";
            try
            {
                var vi = FileVersionInfo.GetVersionInfo(mainFull);
                if (!string.IsNullOrWhiteSpace(vi.FileVersion)) version = vi.FileVersion.Split(' ')[0];
            }
            catch { /* keep default */ }
        }

        byte[]? customIcon = null;
        if (!string.IsNullOrWhiteSpace(iconPath))
        {
            if (!File.Exists(iconPath)) throw new ArgumentException("Icon file not found: " + iconPath);
            customIcon = File.ReadAllBytes(iconPath);
        }

        var options = new BundlePackOptions
        {
            SourceFolder = sourceRoot,
            MainExeRelativePath = mainExe,
            OutputPath = Path.GetFullPath(output),
            AppName = name,
            AppVersion = version,
            Publisher = publisher ?? "",
            Compression = compression,
            CustomIconBytes = customIcon,
            WorkDirAtRoot = workDirRoot,
        };

        int lastPrinted = -1;
        var progress = new Progress<BundleProgress>(p =>
        {
            if (quiet) return;
            if (p.Stage == BundleStage.Packing)
            {
                int pct = (int)(p.Fraction * 100);
                if (pct >= lastPrinted + 10 || pct == 100)
                {
                    lastPrinted = pct;
                    Console.WriteLine($"  packing {pct,3}%  ({p.FilesDone}/{p.FilesTotal} files)  {p.CurrentItem}");
                }
            }
        });

        if (!quiet) Console.WriteLine($"Packing '{name}' from {sourceRoot} ...");
        BundlePackResult result = BundlePacker.PackAsync(options, progress).GetAwaiter().GetResult();

        Console.WriteLine();
        Console.WriteLine("Done.");
        Console.WriteLine("  Output     : " + result.OutputPath);
        Console.WriteLine("  Bundle size: " + FormatBytes(result.FileSize) + " (" + result.FileSize.ToString("N0", CultureInfo.InvariantCulture) + " bytes)");
        Console.WriteLine("  Source size: " + FormatBytes(result.SourceSize) + " (" + result.FileCount + " files, " + result.FolderCount + " folders)");
        Console.WriteLine("  Compression: " + options.Compression);
        Console.WriteLine("  Icon       : " + result.IconSource);
        Console.WriteLine("  Launcher   : " + FormatBytes(result.StubSize));
        Console.WriteLine("  SHA-256    : " + result.Sha256Hex);
        Console.WriteLine("  Duration   : " + result.Duration.TotalSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " s");
        return 0;
    }

    private static string? PickDefaultMainExe(string sourceRoot)
    {
        try
        {
            var rootExes = Directory.EnumerateFiles(sourceRoot, "*.exe", SearchOption.TopDirectoryOnly)
                .Where(p => !Path.GetFileName(p).StartsWith(".", StringComparison.Ordinal))
                .OrderByDescending(p => new FileInfo(p).Length)
                .ToList();
            if (rootExes.Count > 0) return Path.GetFileName(rootExes[0]);

            var anyExe = Directory.EnumerateFiles(sourceRoot, "*.exe", SearchOption.AllDirectories)
                .Where(p => (File.GetAttributes(p) & FileAttributes.ReparsePoint) == 0)
                .OrderBy(p => p.Count(c => c == Path.DirectorySeparatorChar))
                .ThenByDescending(p => new FileInfo(p).Length)
                .FirstOrDefault();
            return anyExe is null ? null : Path.GetRelativePath(sourceRoot, anyExe);
        }
        catch
        {
            return null;
        }
    }

    private static string FormatBytes(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB" };
        double value = bytes;
        int u = 0;
        while (value >= 1024 && u < units.Length - 1)
        {
            value /= 1024;
            u++;
        }
        return u == 0 ? $"{value:0} {units[u]}" : $"{value:0.##} {units[u]}";
    }

    public static string GetVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        return v is null ? "1.0.0" : $"{v.Major}.{v.Minor}.{v.Build}";
    }
}
